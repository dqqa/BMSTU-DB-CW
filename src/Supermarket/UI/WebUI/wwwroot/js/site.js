document.addEventListener("DOMContentLoaded", () => {
    const syncQuantityInput = (quantityInput, unit) => {
        if (!quantityInput) {
            return;
        }

        if (unit === "кг") {
            quantityInput.step = "0.01";
            quantityInput.min = "0.01";
            if (!quantityInput.value || Number(quantityInput.value) <= 0) {
                quantityInput.value = "0.01";
            }
            return;
        }

        quantityInput.step = "1";
        quantityInput.min = "1";
        const currentValue = Number(quantityInput.value || "1");
        quantityInput.value = String(Math.max(1, Math.round(currentValue)));
    };

    document.querySelectorAll("[data-product-search]").forEach(searchInput => {
        const targetId = searchInput.dataset.productTarget;
        const endpoint = searchInput.dataset.productEndpoint;
        const unitTargetId = searchInput.dataset.productUnitTarget;
        const hiddenInput = targetId ? document.getElementById(targetId) : null;
        const unitInput = unitTargetId ? document.getElementById(unitTargetId) : null;
        const quantityInput = unitTargetId
            ? document.querySelector("[data-quantity-input='inventory-product']")
            : null;
        const listId = searchInput.getAttribute("list");
        const datalist = listId ? document.getElementById(listId) : null;

        if (!hiddenInput || !endpoint || !datalist) {
            return;
        }

        const syncSelectedProduct = () => {
            const selectedOption = Array.from(datalist.options)
                .find(option => option.value === searchInput.value);

            if (!selectedOption) {
                hiddenInput.value = "";
                if (unitInput) {
                    unitInput.value = "шт";
                    syncQuantityInput(quantityInput, "шт");
                }

                return;
            }

            hiddenInput.value = selectedOption.dataset.productId || "";
            if (unitInput) {
                unitInput.value = selectedOption.dataset.unit || "шт";
                syncQuantityInput(quantityInput, unitInput.value);
            }
        };

        let searchTimeoutId = 0;

        const loadProducts = async query => {
            if (query.trim().length < 2) {
                datalist.innerHTML = "";
                syncSelectedProduct();
                return;
            }

            const url = `${endpoint}?query=${encodeURIComponent(query.trim())}`;
            const response = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
            if (!response.ok) {
                return;
            }

            const products = await response.json();
            datalist.innerHTML = "";

            products.forEach(product => {
                const option = document.createElement("option");
                option.value = product.displayText;
                option.dataset.productId = String(product.id);
                if (product.units) {
                    option.dataset.unit = product.units;
                }

                datalist.appendChild(option);
            });

            syncSelectedProduct();
        };

        searchInput.addEventListener("input", () => {
            window.clearTimeout(searchTimeoutId);
            searchTimeoutId = window.setTimeout(() => {
                loadProducts(searchInput.value);
            }, 200);
        });

        searchInput.addEventListener("change", syncSelectedProduct);
        searchInput.addEventListener("blur", syncSelectedProduct);

        if (unitInput) {
            syncQuantityInput(quantityInput, unitInput.value);
        }
    });
});
