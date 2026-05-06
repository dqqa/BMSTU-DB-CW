document.addEventListener("DOMContentLoaded", () => {
    const unitSelect = document.querySelector("[data-unit-select='inventory-product']");
    const quantityInput = document.querySelector("[data-quantity-input='inventory-product']");

    if (!unitSelect || !quantityInput) {
        return;
    }

    const syncQuantityInput = () => {
        const selectedOption = unitSelect.options[unitSelect.selectedIndex];
        const unit = selectedOption?.dataset.unit === "кг" ? "кг" : "шт";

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

    unitSelect.addEventListener("change", syncQuantityInput);
    syncQuantityInput();
});
