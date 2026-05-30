#!/usr/bin/env python3
from __future__ import annotations

import argparse
import base64
import datetime as dt
import hashlib
import itertools
import os
import random
import secrets
import shutil
import subprocess
import sys
import tempfile
from dataclasses import dataclass
from decimal import Decimal, ROUND_HALF_UP
from pathlib import Path
from typing import Iterable


DEFAULT_DSN = "Host=127.0.0.1;Port=54320;Database=supermarket;Username=supermarket;Password=supermarket"
DEFAULT_PASSWORD = "TestPass123!"

ROLE_USER = 1
ROLE_MANAGER = 2
ROLE_ADMIN = 3

STATUS_PENDING = 0
STATUS_CONFIRMED = 1
STATUS_PREPARING = 2
STATUS_OUT_FOR_DELIVERY = 3
STATUS_DELIVERED = 4
STATUS_CANCELLED = 5

DELIVERY_PICKUP = 0
DELIVERY_COURIER = 1


@dataclass(frozen=True)
class Counts:
    categories: int = 24
    stores: int = 30
    users: int = 1200
    products: int = 1000
    carts: int = 1000
    orders: int = 4000
    reviews: int = 4000
    couriers: int = 200
    managers: int = 30
    extra_addresses: int = 600


@dataclass(frozen=True)
class CategorySpec:
    name: str
    nouns: tuple[str, ...]
    brands: tuple[str, ...]
    variants: tuple[str, ...]
    packs: tuple[str, ...]
    unit: str


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Generate synthetic data for Supermarket PostgreSQL database.")
    parser.add_argument("--dsn", default=os.environ.get("SUPERMARKET_POSTGRES_DSN", DEFAULT_DSN))
    parser.add_argument("--seed", type=int, default=42)
    parser.add_argument("--password", default=DEFAULT_PASSWORD)
    parser.add_argument("--mode", choices=("full", "catalog-only"), default="full")
    parser.add_argument("--products", type=int, default=Counts.products)
    parser.add_argument("--keep-sql", action="store_true")
    return parser.parse_args()


def parse_npgsql_dsn(dsn: str) -> dict[str, str]:
    result: dict[str, str] = {}
    for part in dsn.split(";"):
        part = part.strip()
        if not part or "=" not in part:
            continue
        key, value = part.split("=", 1)
        result[key.strip().lower()] = value.strip()
    required = ("host", "port", "database", "username", "password")
    missing = [key for key in required if key not in result]
    if missing:
        raise ValueError(f"Missing connection string keys: {', '.join(missing)}")
    return result


def hash_password(password: str) -> str:
    iterations = 100_000
    salt = secrets.token_bytes(16)
    derived = hashlib.pbkdf2_hmac("sha256", password.encode("utf-8"), salt, iterations, dklen=32)
    return ".".join(
        (
            str(iterations),
            base64.b64encode(salt).decode("ascii"),
            base64.b64encode(derived).decode("ascii"),
        )
    )


def sql_literal(value: object | None) -> str:
    if value is None:
        return "NULL"
    if isinstance(value, bool):
        return "TRUE" if value else "FALSE"
    if isinstance(value, int):
        return str(value)
    if isinstance(value, Decimal):
        return format(value, "f")
    if isinstance(value, dt.datetime):
        return "'" + value.strftime("%Y-%m-%d %H:%M:%S") + "'"
    if isinstance(value, str):
        return "'" + value.replace("\\", "\\\\").replace("'", "''") + "'"
    raise TypeError(f"Unsupported SQL literal type: {type(value)!r}")


def batched_insert(table: str, columns: Iterable[str], rows: list[tuple[object | None, ...]], batch_size: int = 1000) -> list[str]:
    columns_sql = ", ".join(columns)
    statements: list[str] = []
    for start in range(0, len(rows), batch_size):
        chunk = rows[start : start + batch_size]
        values_sql = ",\n".join(
            "(" + ", ".join(sql_literal(value) for value in row) + ")"
            for row in chunk
        )
        statements.append(f"INSERT INTO {table} ({columns_sql}) VALUES\n{values_sql};")
    return statements


def quantity_for_unit(rng: random.Random, unit: str, large: bool) -> Decimal:
    if unit == "кг":
        raw = rng.uniform(15.0, 180.0) if large else rng.uniform(0.25, 4.75)
        return Decimal(str(raw)).quantize(Decimal("0.001"), rounding=ROUND_HALF_UP)
    upper = 240 if large else 8
    lower = 15 if large else 1
    return Decimal(rng.randint(lower, upper))


def build_category_specs() -> list[CategorySpec]:
    return [
        CategorySpec("Молочные продукты", ("Молоко", "Кефир", "Ряженка", "Йогурт", "Сливки"), ("Простоквашино", "Домик в деревне", "Село Зеленое", "Каждый день"), ("2.5%", "3.2%", "безлактозное", "топленое"), ("930 мл", "1 л", "450 мл", "500 мл"), "шт"),
        CategorySpec("Сыры", ("Сыр", "Брынза", "Моцарелла", "Пармезан", "Гауда"), ("Белебеевский", "Сыробогатов", "President", "Valio"), ("45%", "50%", "сливочный", "легкий"), ("200 г", "300 г", "400 г"), "кг"),
        CategorySpec("Хлеб и выпечка", ("Хлеб", "Батон", "Багет", "Булочка", "Лаваш"), ("Черемушки", "Каравай", "Хлебный дом", "Каждый день"), ("нарезной", "цельнозерновой", "ржаной", "пшеничный"), ("300 г", "400 г", "500 г"), "шт"),
        CategorySpec("Мясо", ("Филе куриное", "Говядина", "Свинина", "Фарш", "Стейк"), ("Мираторг", "Самсон", "Индилайт", "Петелинка"), ("охлажденное", "фермерское", "отборное"), ("700 г", "900 г", "1 кг"), "кг"),
        CategorySpec("Рыба", ("Филе лосося", "Минтай", "Треска", "Скумбрия", "Форель"), ("Русское море", "Балтийский берег", "Vici", "Каждый день"), ("охлажденная", "слабосоленая", "замороженная"), ("300 г", "500 г", "1 кг"), "кг"),
        CategorySpec("Овощи", ("Картофель", "Морковь", "Лук", "Томаты", "Огурцы"), ("Фермерский", "Тепличный", "Каждый день"), ("мытые", "свежие", "отборные"), ("1 кг", "2 кг", "500 г"), "кг"),
        CategorySpec("Фрукты", ("Яблоки", "Груши", "Бананы", "Апельсины", "Мандарины"), ("Голден", "Гала", "Эквадор", "Марокко"), ("спелые", "отборные", "сладкие"), ("1 кг", "1.5 кг", "2 кг"), "кг"),
        CategorySpec("Крупы", ("Рис", "Гречка", "Булгур", "Пшено", "Овсяные хлопья"), ("Увелка", "Мистраль", "Националь", "Каждый день"), ("пропаренный", "цельнозерновой", "быстрого приготовления"), ("800 г", "900 г", "1 кг"), "шт"),
        CategorySpec("Макароны", ("Спагетти", "Пенне", "Фузилли", "Рожки", "Лапша"), ("Barilla", "Makfa", "Щебекинские", "Каждый день"), ("из твердых сортов", "цельнозерновые", "классические"), ("400 г", "450 г", "500 г"), "шт"),
        CategorySpec("Консервы", ("Тунец", "Горошек", "Кукуруза", "Фасоль", "Шпроты"), ("Bonduelle", "Heinz", "Каждый день", "6 соток"), ("в собственном соку", "натуральные", "нежные"), ("185 г", "325 г", "400 г"), "шт"),
        CategorySpec("Напитки", ("Сок", "Нектар", "Вода", "Лимонад", "Морс"), ("Добрый", "Rich", "J7", "Святой источник"), ("апельсиновый", "яблочный", "газированный", "негазированный"), ("0.5 л", "0.9 л", "1 л", "1.5 л"), "шт"),
        CategorySpec("Чай и кофе", ("Чай", "Кофе", "Капсулы", "Цикорий", "Какао"), ("Greenfield", "Ahmad", "Jacobs", "Nescafe"), ("черный", "зеленый", "молотый", "растворимый"), ("25 пак", "95 г", "150 г", "250 г"), "шт"),
        CategorySpec("Сладости", ("Шоколад", "Печенье", "Конфеты", "Вафли", "Зефир"), ("Аленка", "Красный Октябрь", "Milka", "Каждый день"), ("молочный", "горький", "сливочный", "с начинкой"), ("85 г", "180 г", "250 г"), "шт"),
        CategorySpec("Снеки", ("Чипсы", "Сухарики", "Орехи", "Попкорн", "Крекеры"), ("Lay's", "ХрусTeam", "J7", "Каждый день"), ("с солью", "с сыром", "с паприкой", "барбекю"), ("70 г", "100 г", "150 г"), "шт"),
        CategorySpec("Заморозка", ("Пельмени", "Вареники", "Овощная смесь", "Пицца", "Наггетсы"), ("Сибирская коллекция", "Каждый день", "Морозко", "Ермолино"), ("домашние", "классические", "с сыром"), ("400 г", "700 г", "900 г"), "шт"),
        CategorySpec("Детское питание", ("Пюре", "Каша", "Смесь", "Сок детский", "Творожок"), ("ФрутоНяня", "Агуша", "Nutrilon", "Nestogen"), ("яблочное", "гречневая", "молочная", "без сахара"), ("90 г", "200 мл", "350 г"), "шт"),
        CategorySpec("Бытовая химия", ("Порошок", "Гель для стирки", "Средство для мытья посуды", "Чистящее средство", "Кондиционер"), ("Ariel", "Persil", "AOS", "Synergetic"), ("универсальный", "антибактериальный", "свежесть"), ("450 мл", "1 л", "3 кг"), "шт"),
        CategorySpec("Товары для дома", ("Губка", "Салфетки", "Пакеты для мусора", "Туалетная бумага", "Бумажные полотенца"), ("Каждый день", "Papia", "Zewa", "OfficeClean"), ("эконом", "мягкие", "двухслойные"), ("4 шт", "8 шт", "12 шт"), "шт"),
        CategorySpec("Косметика и гигиена", ("Шампунь", "Гель для душа", "Мыло", "Зубная паста", "Дезодорант"), ("Nivea", "Palmolive", "Colgate", "Syoss"), ("увлажняющий", "свежесть", "для чувствительной кожи"), ("250 мл", "400 мл", "100 мл"), "шт"),
        CategorySpec("Колбасы", ("Колбаса", "Сосиски", "Ветчина", "Сервелат", "Бекон"), ("Вязанка", "Черкизово", "Останкино", "Мираторг"), ("вареная", "копченая", "сливочные", "докторская"), ("300 г", "400 г", "500 г"), "кг"),
        CategorySpec("Соусы и специи", ("Кетчуп", "Майонез", "Соус", "Горчица", "Смесь специй"), ("Heinz", "Махеевъ", "Calve", "Kotanyi"), ("томатный", "сливочный", "острый", "классический"), ("190 г", "350 г", "500 г"), "шт"),
        CategorySpec("Масла", ("Масло подсолнечное", "Масло оливковое", "Масло сливочное", "Маргарин", "Топленое масло"), ("Олейна", "Слобода", "Borges", "Экомилк"), ("рафинированное", "экстра вирджин", "82.5%"), ("180 г", "500 мл", "1 л"), "шт"),
        CategorySpec("Полуфабрикаты", ("Котлеты", "Блинчики", "Сырники", "Голубцы", "Чебуреки"), ("Мираторг", "Ермолино", "Каждый день", "Морозко"), ("домашние", "классические", "с мясом"), ("360 г", "500 г", "700 г"), "шт"),
        CategorySpec("Завтраки", ("Мюсли", "Хлопья", "Гранола", "Подушечки", "Сухой завтрак"), ("Nestle", "Любятово", "Matti", "Каждый день"), ("шоколадные", "медовые", "ягодные", "ореховые"), ("250 г", "300 г", "500 г"), "шт"),
    ]


def build_categories(counts: Counts) -> list[dict[str, object]]:
    specs = build_category_specs()[: counts.categories]
    categories = []
    for index, spec in enumerate(specs, start=1):
        categories.append({"id": index, "name": spec.name, "spec": spec})
    return categories


def build_products(counts: Counts, categories: list[dict[str, object]], rng: random.Random) -> list[dict[str, object]]:
    products: list[dict[str, object]] = []
    seen_names: set[str] = set()
    product_id = 1

    for category in categories:
        spec: CategorySpec = category["spec"]  # type: ignore[assignment]
        combinations = list(itertools.product(spec.nouns, spec.brands, spec.variants, spec.packs))
        rng.shuffle(combinations)
        per_category_target = max(1, counts.products // len(categories))

        for noun, brand, variant, pack in combinations:
            if len(products) >= counts.products:
                break
            if sum(1 for item in products if item["category_id"] == category["id"]) >= per_category_target + 8:
                break

            if spec.unit == "кг":
                name = f"{noun} {brand} {variant} {pack}"
            else:
                name = f"{noun} {brand} {variant} {pack}"
            name = " ".join(name.split())

            if name in seen_names:
                continue
            seen_names.add(name)

            base_price = Decimal(str(rng.uniform(45, 980))).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)
            if spec.unit == "кг":
                base_price = (base_price * Decimal("1.35")).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)
            discount = Decimal(rng.choice([0, 0, 0, 5, 10, 15, 20])).quantize(Decimal("0.01"))
            products.append(
                {
                    "id": product_id,
                    "category_id": category["id"],
                    "name": name,
                    "price": base_price,
                    "units": spec.unit,
                    "discount": discount,
                }
            )
            product_id += 1

    if len(products) < counts.products:
        spec_cycle = itertools.cycle(category["spec"] for category in categories)
        while len(products) < counts.products:
            spec = next(spec_cycle)
            name = f"{spec.nouns[0]} {spec.brands[0]} серия {len(products) + 1} {spec.packs[0]}"
            if name in seen_names:
                continue
            seen_names.add(name)
            price = Decimal(str(rng.uniform(45, 980))).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)
            products.append(
                {
                    "id": product_id,
                    "category_id": next(category["id"] for category in categories if category["spec"] == spec),
                    "name": name,
                    "price": price,
                    "units": spec.unit,
                    "discount": Decimal("0.00"),
                }
            )
            product_id += 1

    return products[: counts.products]


def build_stores(counts: Counts, rng: random.Random) -> list[dict[str, object]]:
    cities = ("Москва", "Санкт-Петербург", "Казань", "Екатеринбург", "Нижний Новгород", "Самара")
    streets = ("Ленина", "Советская", "Мира", "Победы", "Центральная", "Школьная", "Садовая", "Молодежная")
    stores = []
    for store_id in range(1, counts.stores + 1):
        city = rng.choice(cities)
        street = rng.choice(streets)
        building = rng.randint(1, 120)
        stores.append(
            {
                "id": store_id,
                "address": f"{city}, ул. {street}, д. {building}",
                "area": Decimal(str(rng.uniform(450, 3200))).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP),
                "phone_number": f"+7{rng.randint(9000000000, 9999999999)}",
            }
        )
    return stores


def build_users(counts: Counts, rng: random.Random, password: str) -> tuple[list[dict[str, object]], list[int], list[int], int]:
    first_names = ("Иван", "Алексей", "Дмитрий", "Сергей", "Андрей", "Максим", "Анна", "Мария", "Елена", "Ольга", "Наталья", "Ирина", "Татьяна", "Екатерина")
    last_names = ("Иванов", "Петров", "Сидоров", "Смирнов", "Кузнецов", "Попов", "Васильев", "Соколов", "Морозов", "Новиков")
    patronymics = ("Иванович", "Петрович", "Сергеевич", "Алексеевич", "Дмитриевич", "Андреевна", "Ивановна", "Сергеевна", "Алексеевна")

    users: list[dict[str, object]] = []

    def append_user(full_name: str, login: str, email: str, role: int) -> int:
        user_id = len(users) + 1
        users.append(
            {
                "id": user_id,
                "full_name": full_name,
                "email": email,
                "login": login,
                "password_hash": hash_password(password),
                "role": role,
                "phone": f"+7{rng.randint(9000000000, 9999999999)}",
                "created_at_utc": dt.datetime(2024, 1, 1) + dt.timedelta(days=rng.randint(0, 500), minutes=rng.randint(0, 1439)),
            }
        )
        return user_id

    admin_id = append_user("Главный Администратор", "admin_demo", "admin_demo@example.com", ROLE_ADMIN)

    manager_ids: list[int] = []
    manager_ids.append(append_user("Демо Менеджер", "manager_demo_01", "manager_demo_01@example.com", ROLE_MANAGER))
    for idx in range(2, counts.managers + 1):
        manager_ids.append(
            append_user(
                f"{rng.choice(last_names)} {rng.choice(first_names)} {rng.choice(patronymics)}",
                f"manager_{idx:03d}",
                f"manager_{idx:03d}@example.com",
                ROLE_MANAGER,
            )
        )

    courier_ids: list[int] = []
    courier_ids.append(append_user("Демо Курьер", "courier_demo_01", "courier_demo_01@example.com", ROLE_USER))
    for idx in range(2, counts.couriers + 1):
        courier_ids.append(
            append_user(
                f"{rng.choice(last_names)} {rng.choice(first_names)} {rng.choice(patronymics)}",
                f"courier_{idx:03d}",
                f"courier_{idx:03d}@example.com",
                ROLE_USER,
            )
        )

    remaining = counts.users - len(users)
    if remaining < 1:
        raise ValueError("User count is too small for the selected staff counts.")

    append_user("Демо Пользователь", "user_demo_01", "user_demo_01@example.com", ROLE_USER)
    for idx in range(2, remaining + 1):
        append_user(
            f"{rng.choice(last_names)} {rng.choice(first_names)} {rng.choice(patronymics)}",
            f"user_{idx:04d}",
            f"user_{idx:04d}@example.com",
            ROLE_USER,
        )

    return users, manager_ids, courier_ids, admin_id


def build_addresses(counts: Counts, users: list[dict[str, object]], rng: random.Random) -> tuple[list[dict[str, object]], dict[int, list[int]]]:
    cities = ("Москва", "Санкт-Петербург", "Казань", "Екатеринбург", "Самара", "Уфа", "Пермь")
    streets = ("Ленина", "Советская", "Победы", "Гагарина", "Мира", "Садовая", "Парковая", "Школьная")
    addresses: list[dict[str, object]] = []
    by_user: dict[int, list[int]] = {int(user["id"]): [] for user in users}

    def add_address(user_id: int) -> None:
        address_id = len(addresses) + 1
        addresses.append(
            {
                "id": address_id,
                "user_id": user_id,
                "city": rng.choice(cities),
                "street": rng.choice(streets),
                "house": str(rng.randint(1, 180)),
                "apartment": str(rng.randint(1, 220)),
                "postal_code": f"{rng.randint(100000, 699999)}",
            }
        )
        by_user[user_id].append(address_id)

    for user in users:
        add_address(int(user["id"]))

    for _ in range(counts.extra_addresses):
        add_address(int(rng.choice(users)["id"]))

    return addresses, by_user


def build_store_products(stores: list[dict[str, object]], products: list[dict[str, object]], rng: random.Random) -> list[dict[str, object]]:
    rows = []
    for store in stores:
        for product in products:
            rows.append(
                {
                    "store_id": store["id"],
                    "product_id": product["id"],
                    "quantity": quantity_for_unit(rng, str(product["units"]), large=True),
                }
            )
    return rows


def build_carts(counts: Counts, users: list[dict[str, object]], products: list[dict[str, object]], rng: random.Random, admin_id: int) -> tuple[list[dict[str, object]], list[dict[str, object]]]:
    eligible_users = [int(user["id"]) for user in users if int(user["id"]) != admin_id]
    cart_user_ids = rng.sample(eligible_users, counts.carts)
    carts: list[dict[str, object]] = []
    cart_items: list[dict[str, object]] = []

    for user_id in cart_user_ids:
        cart_id = len(carts) + 1
        created_at = dt.datetime(2025, 1, 1) + dt.timedelta(days=rng.randint(0, 120), hours=rng.randint(0, 23))
        carts.append({"id": cart_id, "user_id": user_id, "created_at_utc": created_at})

        items_count = rng.randint(5, 9)
        chosen_products = rng.sample(products, items_count)
        for product in chosen_products:
            cart_items.append(
                {
                    "id": len(cart_items) + 1,
                    "cart_id": cart_id,
                    "product_id": product["id"],
                    "quantity": quantity_for_unit(rng, str(product["units"]), large=False),
                }
            )

    return carts, cart_items


def choose_order_status(rng: random.Random, delivery_type: int) -> int:
    if delivery_type == DELIVERY_PICKUP:
        return rng.choices(
            [STATUS_PENDING, STATUS_CONFIRMED, STATUS_PREPARING, STATUS_DELIVERED, STATUS_CANCELLED],
            weights=[15, 22, 25, 30, 8],
            k=1,
        )[0]
    return rng.choices(
        [STATUS_PENDING, STATUS_CONFIRMED, STATUS_PREPARING, STATUS_OUT_FOR_DELIVERY, STATUS_DELIVERED, STATUS_CANCELLED],
        weights=[14, 18, 23, 15, 23, 7],
        k=1,
    )[0]


def build_orders(
    counts: Counts,
    users: list[dict[str, object]],
    addresses_by_user: dict[int, list[int]],
    stores: list[dict[str, object]],
    products: list[dict[str, object]],
    courier_ids: list[int],
    rng: random.Random,
    admin_id: int,
) -> tuple[list[dict[str, object]], list[dict[str, object]]]:
    eligible_users = [int(user["id"]) for user in users if int(user["id"]) != admin_id]
    orders: list[dict[str, object]] = []
    order_items: list[dict[str, object]] = []

    courier_profile_ids = list(range(1, len(courier_ids) + 1))

    for _ in range(counts.orders):
        user_id = rng.choice(eligible_users)
        store = rng.choice(stores)
        delivery_type = rng.choices([DELIVERY_PICKUP, DELIVERY_COURIER], weights=[30, 70], k=1)[0]
        status = choose_order_status(rng, delivery_type)
        created_at = dt.datetime(2024, 6, 1) + dt.timedelta(days=rng.randint(0, 330), hours=rng.randint(0, 23), minutes=rng.randint(0, 59))
        pay_before = created_at + dt.timedelta(minutes=30)
        deliver_at = None
        courier_id = None

        if delivery_type == DELIVERY_COURIER and status in (STATUS_OUT_FOR_DELIVERY, STATUS_DELIVERED):
            courier_id = rng.choice(courier_profile_ids)
        if status == STATUS_DELIVERED:
            deliver_at = created_at + dt.timedelta(hours=rng.randint(1, 72))

        order_id = len(orders) + 1
        orders.append(
            {
                "id": order_id,
                "user_id": user_id,
                "store_id": store["id"],
                "address_id": rng.choice(addresses_by_user[user_id]),
                "courier_id": courier_id,
                "status": status,
                "delivery_type": delivery_type,
                "created_at_utc": created_at,
                "pay_before_utc": pay_before,
                "deliver_at_utc": deliver_at,
            }
        )

        items_count = rng.randint(2, 5)
        chosen_products = rng.sample(products, items_count)
        for product in chosen_products:
            order_items.append(
                {
                    "id": len(order_items) + 1,
                    "order_id": order_id,
                    "product_id": product["id"],
                    "product_name": product["name"],
                    "quantity": quantity_for_unit(rng, str(product["units"]), large=False),
                    "unit_price": product["price"],
                    "discount": product["discount"],
                }
            )

    return orders, order_items


def build_reviews(counts: Counts, users: list[dict[str, object]], products: list[dict[str, object]], rng: random.Random, admin_id: int) -> list[dict[str, object]]:
    templates = [
        "Хороший товар, покупаю не в первый раз.",
        "Нормальное качество, соответствует ожиданиям.",
        "Свежий товар, претензий нет.",
        "Удобная упаковка и приятный вкус.",
        "Цена и качество меня устроили.",
        "Для своей цены очень достойный вариант.",
        "Брал для семьи, всем понравилось.",
        "Понравился состав и срок годности.",
        "Качественный товар, рекомендую.",
        "Хороший продукт для повседневной покупки.",
    ]
    reviews: list[dict[str, object]] = []
    used_pairs: set[tuple[int, int]] = set()
    eligible_user_ids = [int(user["id"]) for user in users if int(user["id"]) != admin_id]

    while len(reviews) < counts.reviews:
        user_id = rng.choice(eligible_user_ids)
        product = rng.choice(products)
        pair = (user_id, int(product["id"]))
        if pair in used_pairs:
            continue
        used_pairs.add(pair)
        reviews.append(
            {
                "id": len(reviews) + 1,
                "user_id": user_id,
                "product_id": product["id"],
                "text": rng.choice(templates),
                "rating": rng.choices([3, 4, 5], weights=[15, 35, 50], k=1)[0],
                "created_at_utc": dt.datetime(2024, 7, 1) + dt.timedelta(days=rng.randint(0, 300), minutes=rng.randint(0, 1439)),
            }
        )

    return reviews


def build_sql_script(
    categories: list[dict[str, object]],
    stores: list[dict[str, object]],
    products: list[dict[str, object]],
    users: list[dict[str, object]],
    couriers: list[dict[str, object]],
    managers: list[dict[str, object]],
    store_products: list[dict[str, object]],
    addresses: list[dict[str, object]],
    carts: list[dict[str, object]],
    cart_items: list[dict[str, object]],
    orders: list[dict[str, object]],
    order_items: list[dict[str, object]],
    reviews: list[dict[str, object]],
) -> str:
    statements = [
        "BEGIN;",
        "TRUNCATE TABLE product_promotions, promotions, order_items, orders, cart_items, carts, reviews, store_products, managers, couriers, products, categories, addresses, stores, users RESTART IDENTITY CASCADE;",
    ]

    statements += batched_insert("categories", ("name",), [(row["name"],) for row in categories])
    statements += batched_insert("stores", ("address", "area", "phone_number"), [(row["address"], row["area"], row["phone_number"]) for row in stores])
    statements += batched_insert("products", ("category_id", "name", "price", "units", "discount"), [(row["category_id"], row["name"], row["price"], row["units"], row["discount"]) for row in products])
    statements += batched_insert("users", ("created_at_utc", "full_name", "email", "login", "password_hash", "role", "phone"), [(row["created_at_utc"], row["full_name"], row["email"], row["login"], row["password_hash"], row["role"], row["phone"]) for row in users])
    statements += batched_insert("couriers", ("user_id",), [(row["user_id"],) for row in couriers])
    statements += batched_insert("managers", ("user_id", "store_id", "hired_at_utc"), [(row["user_id"], row["store_id"], row["hired_at_utc"]) for row in managers])
    statements += batched_insert("store_products", ("store_id", "product_id", "quantity"), [(row["store_id"], row["product_id"], row["quantity"]) for row in store_products])
    statements += batched_insert("addresses", ("user_id", "city", "street", "house", "apartment", "postal_code"), [(row["user_id"], row["city"], row["street"], row["house"], row["apartment"], row["postal_code"]) for row in addresses])
    statements += batched_insert("carts", ("user_id", "created_at_utc"), [(row["user_id"], row["created_at_utc"]) for row in carts])
    statements += batched_insert("cart_items", ("cart_id", "product_id", "quantity"), [(row["cart_id"], row["product_id"], row["quantity"]) for row in cart_items])
    statements += batched_insert("orders", ("user_id", "store_id", "address_id", "courier_id", "status", "delivery_type", "created_at_utc", "pay_before_utc", "deliver_at_utc"), [(row["user_id"], row["store_id"], row["address_id"], row["courier_id"], row["status"], row["delivery_type"], row["created_at_utc"], row["pay_before_utc"], row["deliver_at_utc"]) for row in orders])
    statements += batched_insert("order_items", ("order_id", "product_id", "product_name", "quantity", "unit_price", "discount"), [(row["order_id"], row["product_id"], row["product_name"], row["quantity"], row["unit_price"], row["discount"]) for row in order_items])
    statements += batched_insert("reviews", ("user_id", "product_id", "text", "rating", "created_at_utc"), [(row["user_id"], row["product_id"], row["text"], row["rating"], row["created_at_utc"]) for row in reviews])
    statements.append("COMMIT;")
    return "\n\n".join(statements) + "\n"


def build_catalog_only_sql_script(
    products: list[dict[str, object]],
    store_products: list[dict[str, object]],
) -> str:
    statements = [
        "BEGIN;",
        "TRUNCATE TABLE product_promotions, order_items, cart_items, reviews, store_products, products RESTART IDENTITY CASCADE;",
    ]

    statements += batched_insert(
        "products",
        ("category_id", "name", "price", "units", "discount"),
        [(row["category_id"], row["name"], row["price"], row["units"], row["discount"]) for row in products],
    )
    statements += batched_insert(
        "store_products",
        ("store_id", "product_id", "quantity"),
        [(row["store_id"], row["product_id"], row["quantity"]) for row in store_products],
    )
    statements.append("COMMIT;")
    return "\n\n".join(statements) + "\n"


def run_psql(sql_path: Path, dsn_parts: dict[str, str]) -> None:
    if shutil.which("psql") is None:
        raise RuntimeError("psql was not found in PATH. Install PostgreSQL client tools first.")

    env = os.environ.copy()
    env["PGPASSWORD"] = dsn_parts["password"]
    command = [
        "psql",
        "-v",
        "ON_ERROR_STOP=1",
        "-h",
        dsn_parts["host"],
        "-p",
        dsn_parts["port"],
        "-U",
        dsn_parts["username"],
        "-d",
        dsn_parts["database"],
        "-f",
        str(sql_path),
    ]
    subprocess.run(command, check=True, env=env)


def main() -> int:
    args = parse_args()
    counts = Counts(products=args.products)
    rng = random.Random(args.seed)
    dsn_parts = parse_npgsql_dsn(args.dsn)

    categories = build_categories(counts)
    stores = build_stores(counts, rng)
    products = build_products(counts, categories, rng)
    store_products = build_store_products(stores, products, rng)

    users: list[dict[str, object]] = []
    addresses: list[dict[str, object]] = []
    carts: list[dict[str, object]] = []
    cart_items: list[dict[str, object]] = []
    orders: list[dict[str, object]] = []
    order_items: list[dict[str, object]] = []
    reviews: list[dict[str, object]] = []
    couriers: list[dict[str, object]] = []
    managers: list[dict[str, object]] = []

    if args.mode == "full":
        users, manager_user_ids, courier_user_ids, admin_id = build_users(counts, rng, args.password)
        addresses, addresses_by_user = build_addresses(counts, users, rng)
        carts, cart_items = build_carts(counts, users, products, rng, admin_id)
        orders, order_items = build_orders(counts, users, addresses_by_user, stores, products, courier_user_ids, rng, admin_id)
        reviews = build_reviews(counts, users, products, rng, admin_id)

        couriers = [{"user_id": user_id} for user_id in courier_user_ids]
        managers = [
            {
                "user_id": user_id,
                "store_id": index + 1,
                "hired_at_utc": dt.datetime(2024, 1, 15) + dt.timedelta(days=index * 3),
            }
            for index, user_id in enumerate(manager_user_ids)
        ]

        sql = build_sql_script(
            categories=categories,
            stores=stores,
            products=products,
            users=users,
            couriers=couriers,
            managers=managers,
            store_products=store_products,
            addresses=addresses,
            carts=carts,
            cart_items=cart_items,
            orders=orders,
            order_items=order_items,
            reviews=reviews,
        )
    else:
        sql = build_catalog_only_sql_script(products, store_products)

    temp_dir = tempfile.mkdtemp(prefix="supermarket-seed-")
    sql_path = Path(temp_dir) / "seed.sql"
    sql_path.write_text(sql, encoding="utf-8")

    try:
        run_psql(sql_path, dsn_parts)
    finally:
        if args.keep_sql:
            print(f"SQL file kept at: {sql_path}")
        else:
            try:
                sql_path.unlink(missing_ok=True)
                Path(temp_dir).rmdir()
            except OSError:
                pass

    print(f"Data generation completed. Mode={args.mode}.")
    if args.mode == "full":
        print(f"Categories: {len(categories)}")
        print(f"Stores: {len(stores)}")
        print(f"Users: {len(users)}")
        print(f"Addresses: {len(addresses)}")
    print(f"Products: {len(products)}")
    print(f"StoreProducts: {len(store_products)}")
    if args.mode == "full":
        print(f"Carts: {len(carts)}")
        print(f"CartItems: {len(cart_items)}")
        print(f"Orders: {len(orders)}")
        print(f"OrderItems: {len(order_items)}")
        print(f"Reviews: {len(reviews)}")
        print(f"Couriers: {len(couriers)}")
        print(f"Managers: {len(managers)}")
        print()
        print("Demo accounts:")
        print(f"  admin_demo / {args.password}")
        print(f"  manager_demo_01 / {args.password}")
        print(f"  courier_demo_01 / {args.password}")
        print(f"  user_demo_01 / {args.password}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
