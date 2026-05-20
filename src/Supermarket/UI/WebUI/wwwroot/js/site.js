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
        const selectedContainer = document.getElementById("inventory-product-selected");
        const quantityInput = unitTargetId
            ? document.querySelector("[data-quantity-input='inventory-product']")
            : null;
        const resultsContainer = document.getElementById("inventory-product-results");

        if (!hiddenInput || !endpoint || !resultsContainer) {
            return;
        }

        const resetSelection = () => {
            hiddenInput.value = "";
            if (unitInput) {
                unitInput.value = "шт";
                syncQuantityInput(quantityInput, "шт");
            }
            if (selectedContainer) {
                selectedContainer.textContent = "";
            }
        };

        let searchTimeoutId = 0;

        const loadProducts = async query => {
            if (query.trim().length < 2) {
                resultsContainer.innerHTML = "";
                resetSelection();
                return;
            }

            const url = `${endpoint}?query=${encodeURIComponent(query.trim())}`;
            const response = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
            if (!response.ok) {
                return;
            }

            const products = await response.json();
            resultsContainer.innerHTML = "";
            resetSelection();

            products.forEach(product => {
                const button = document.createElement("button");
                button.type = "button";
                button.className = "button button--ghost";
                button.textContent = product.displayText;
                button.addEventListener("click", () => {
                    searchInput.value = product.displayText;
                    hiddenInput.value = String(product.id);
                    if (unitInput) {
                        unitInput.value = product.units || "шт";
                        syncQuantityInput(quantityInput, unitInput.value);
                    }
                    if (selectedContainer) {
                        selectedContainer.textContent = `Выбран товар: ${product.displayText}`;
                    }
                    resultsContainer.innerHTML = "";
                });

                const row = document.createElement("div");
                row.className = "form-actions";
                row.appendChild(button);
                resultsContainer.appendChild(row);
            });
        };

        searchInput.addEventListener("input", () => {
            resetSelection();
            window.clearTimeout(searchTimeoutId);
            searchTimeoutId = window.setTimeout(() => {
                loadProducts(searchInput.value);
            }, 200);
        });

        if (unitInput) {
            syncQuantityInput(quantityInput, unitInput.value);
        }
    });
});
