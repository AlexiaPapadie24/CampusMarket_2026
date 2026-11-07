// T6 — Price suggestion widget.
// Calls POST /listings/price-suggestion and shows the suggested price, range and mode.
// The suggestion is advisory: the user still decides the final asking price.

const priceForm = document.getElementById("price-form");
const suggestButton = document.getElementById("suggest");
const resultBox = document.getElementById("result");

function readPriceForm() {
    return {
        category: document.getElementById("category").value,
        condition: document.getElementById("condition").value,
        ageInMonths: Number(document.getElementById("age").value),
        originalPrice: Number(document.getElementById("original-price").value)
    };
}

function validatePriceForm(body) {
    if (!body.category) return "Choose a category.";
    if (!body.condition) return "Choose a condition.";
    if (!Number.isInteger(body.ageInMonths) || body.ageInMonths < 0 || body.ageInMonths > 600) {
        return "Age must be a whole number between 0 and 600 months.";
    }
    if (!Number.isFinite(body.originalPrice) || body.originalPrice <= 0) {
        return "Original price must be greater than zero.";
    }
    return "";
}

function money(value) {
    return Number(value).toFixed(2);
}

function renderSuggestion(data) {
    document.getElementById("suggested-price").textContent = money(data.suggestedPrice);
    document.getElementById("price-range").textContent =
        money(data.min) + " - " + money(data.max) + " RON";
    document.getElementById("price-rmse").textContent = "±" + money(data.rmse) + " RON (RMSE)";

    const mode = document.getElementById("price-mode");
    mode.textContent = data.mode === "model" ? "Model" : "Baseline";
    mode.className = "badge " + (data.mode === "model" ? "badge-model" : "badge-baseline");

    const source = document.getElementById("price-source");
    if (data.sampleSize > 0) {
        source.textContent = "Based on " + data.sampleSize +
            (data.sampleSize === 1 ? " comparable listing" : " comparable listings") +
            " in this category.";
    } else {
        source.textContent = "No comparable sales yet; using the condition/age baseline.";
    }

    resultBox.hidden = false;
}

priceForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    showError("");
    resultBox.hidden = true;

    const body = readPriceForm();
    const validation = validatePriceForm(body);
    if (validation) {
        showError(validation);
        return;
    }

    suggestButton.disabled = true;
    suggestButton.textContent = "Calculating...";

    try {
        const data = await apiPost("/listings/price-suggestion", body);
        renderSuggestion(data);
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        suggestButton.disabled = false;
        suggestButton.textContent = "Get suggestion";
    }
});

loadMemberPicker().catch((error) => showError(getErrorMessage(error)));
