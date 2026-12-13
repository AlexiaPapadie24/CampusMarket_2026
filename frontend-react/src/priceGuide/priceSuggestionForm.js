export const EMPTY_PRICE_FORM = {
    category: "Textbooks",
    condition: "Good",
    ageInMonths: "",
    originalPrice: ""
};

export function getPriceSuggestionValidationError(form) {
    if (!form.category) return "Choose a category.";
    if (!form.condition) return "Choose a condition.";
    if (form.ageInMonths === "") return "Enter the age in months.";

    const ageInMonths = Number(form.ageInMonths);
    if (!Number.isInteger(ageInMonths) || ageInMonths < 0 || ageInMonths > 600) {
        return "Age must be a whole number between 0 and 600 months.";
    }

    const originalPrice = Number(form.originalPrice);
    if (form.originalPrice === "" || !Number.isFinite(originalPrice) || originalPrice <= 0) {
        return "Original price must be greater than zero.";
    }
    if (originalPrice > 1_000_000) return "Original price is too large.";

    return "";
}

export function toPriceSuggestionRequest(form) {
    return {
        category: form.category,
        condition: form.condition,
        ageInMonths: Number(form.ageInMonths),
        originalPrice: Number(form.originalPrice)
    };
}

export function getPriceSuggestionExplanation(result) {
    if (result.mode === "model") {
        return "Estimated by the ML.NET FastTree model trained on sold listings; the range uses the RMSE measured on its test set.";
    }
    if (result.sampleSize === 0) {
        return "No comparable sales yet; using the condition and age baseline.";
    }

    const listingLabel = result.sampleSize === 1 ? "listing" : "listings";
    return `Based on ${result.sampleSize} comparable ${listingLabel} in this category, adjusted for condition and age.`;
}
