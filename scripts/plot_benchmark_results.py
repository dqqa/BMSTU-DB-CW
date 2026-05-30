#!/usr/bin/env python3

from __future__ import annotations

import argparse
import csv
from collections import defaultdict
from pathlib import Path

import matplotlib.pyplot as plt


ROOT = Path(__file__).resolve().parents[1]
DEFAULT_INPUT_DIR = ROOT / "src" / "Supermarket" / "Benchmarks" / "bin" / "Debug" / "net10.0" / "artifacts" / "benchmarks" / "aggregated"
DEFAULT_OUTPUT_DIR = ROOT / "report" / "images"

plt.rcParams.update({
    "font.size": 9,
    "axes.titlesize": 9,
    "axes.labelsize": 9,
    "xtick.labelsize": 8,
    "ytick.labelsize": 8,
    "legend.fontsize": 8,
})


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Generate PNG plots from aggregated benchmark CSV files.")
    parser.add_argument(
        "--input-dir",
        type=Path,
        default=DEFAULT_INPUT_DIR,
        help="Directory containing aggregated benchmark CSV files.",
    )
    parser.add_argument(
        "--output-dir",
        type=Path,
        default=DEFAULT_OUTPUT_DIR,
        help="Directory where PNG plots will be written.",
    )
    return parser.parse_args()


def load_plot_rows(path: Path) -> list[dict[str, float]]:
    with path.open("r", encoding="utf-8", newline="") as handle:
        reader = csv.DictReader(handle)
        rows = []
        for raw in reader:
            rows.append(
                {
                    "product_count": float(raw["product_count"]),
                    "nocache_q1_ms": float(raw["nocache_q1_ms"]),
                    "nocache_median_ms": float(raw["nocache_median_ms"]),
                    "nocache_q3_ms": float(raw["nocache_q3_ms"]),
                    "cache_q1_ms": float(raw["cache_q1_ms"]),
                    "cache_median_ms": float(raw["cache_median_ms"]),
                    "cache_q3_ms": float(raw["cache_q3_ms"]),
                }
            )
    return rows


def load_boxplot_rows(path: Path) -> dict[str, list[float]]:
    grouped: dict[str, list[float]] = defaultdict(list)
    with path.open("r", encoding="utf-8", newline="") as handle:
        reader = csv.DictReader(handle)
        for raw in reader:
            grouped[raw["mode"]].append(float(raw["elapsed_ms"]))
    return grouped


def build_line_chart(plot_rows: list[dict[str, float]], output_path: Path) -> None:
    product_counts = [int(row["product_count"]) for row in plot_rows]

    no_cache_median = [row["nocache_median_ms"] for row in plot_rows]
    no_cache_yerr = [
        [row["nocache_median_ms"] - row["nocache_q1_ms"] for row in plot_rows],
        [row["nocache_q3_ms"] - row["nocache_median_ms"] for row in plot_rows],
    ]

    cache_median = [row["cache_median_ms"] for row in plot_rows]
    cache_yerr = [
        [row["cache_median_ms"] - row["cache_q1_ms"] for row in plot_rows],
        [row["cache_q3_ms"] - row["cache_median_ms"] for row in plot_rows],
    ]

    plt.style.use("seaborn-v0_8-whitegrid")
    fig, ax = plt.subplots(figsize=(9, 5))
    ax.errorbar(
        product_counts,
        no_cache_median,
        yerr=no_cache_yerr,
        fmt="o",
        linestyle="none",
        color="#111111",
        ecolor="#111111",
        capsize=2,
        elinewidth=0.9,
        markeredgewidth=0.8,
        markersize=3.2,
        label="Без кеширования",
    )
    ax.errorbar(
        product_counts,
        cache_median,
        yerr=cache_yerr,
        fmt="s",
        linestyle="none",
        color="#0057b8",
        ecolor="#0057b8",
        capsize=2,
        elinewidth=0.9,
        markeredgewidth=0.8,
        markersize=3.2,
        label="С кешированием",
    )

    ax.set_xlabel("Количество строк")
    ax.set_ylabel("Время выполнения запроса, мс")
    ax.set_title("Зависимость времени выборки каталога от объёма таблицы products")
    ax.legend()
    ax.set_xticks(product_counts)
    ax.tick_params(axis="x", rotation=30)

    fig.tight_layout()
    fig.savefig(output_path, dpi=220)
    plt.close(fig)


def build_boxplot(boxplot_rows: dict[str, list[float]], output_path: Path) -> None:
    plt.style.use("seaborn-v0_8-whitegrid")
    fig, ax = plt.subplots(figsize=(7, 5))

    labels = ["Без кеширования", "С кешированием"]
    data = [
        boxplot_rows.get("NoCache", []),
        boxplot_rows.get("CacheWarm", []),
    ]

    target_count = 50000
    box = ax.boxplot(
        data,
        labels=labels,
        patch_artist=True,
        showfliers=False,
        widths=0.5,
        medianprops={"color": "#111111", "linewidth": 1.0},
        whiskerprops={"color": "#222222", "linewidth": 0.9},
        capprops={"color": "#222222", "linewidth": 0.9},
        boxprops={"edgecolor": "#222222", "linewidth": 0.9},
    )
    colors = ["#d0d0d0", "#7fb3ff"]
    for patch, color in zip(box["boxes"], colors, strict=False):
        patch.set_facecolor(color)

    ax.set_ylabel("Время выполнения запроса, мс")
    ax.set_title(f"Распределение времени выборки каталога при {target_count} товарах")

    fig.tight_layout()
    fig.savefig(output_path, dpi=220)
    plt.close(fig)


def main() -> None:
    args = parse_args()
    input_dir = args.input_dir.resolve()
    output_dir = args.output_dir.resolve()
    output_dir.mkdir(parents=True, exist_ok=True)

    plot_rows = load_plot_rows(input_dir / "catalog_benchmark_plot_data.csv")
    boxplot_rows = load_boxplot_rows(input_dir / "catalog_benchmark_boxplot_data.csv")

    if not plot_rows:
        raise SystemExit("No aggregated plot data found.")

    build_line_chart(plot_rows, output_dir / "catalog_benchmark_line.png")
    build_boxplot(boxplot_rows, output_dir / "catalog_benchmark_boxplot.png")

    print(f"Plots written to {output_dir}")


if __name__ == "__main__":
    main()
