import { useState } from "react";
import { suggestPrice } from "../api.js";
import {
    EMPTY_PRICE_FORM,
    getPriceSuggestionValidationError,
    toPriceSuggestionRequest
} from "../priceGuide/priceSuggestionForm.js";

export function usePriceSuggestion() {
    const [form, setForm] = useState(EMPTY_PRICE_FORM);
    const [result, setResult] = useState(null);
    const [error, setError] = useState("");
    const [saving, setSaving] = useState(false);

    function updateField(field, value) {
        setForm((current) => ({ ...current, [field]: value }));
    }

    async function submit(event) {
        event.preventDefault();
        setError("");
        setResult(null);

        const validationError = getPriceSuggestionValidationError(form);
        if (validationError) {
            setError(validationError);
            return;
        }

        setSaving(true);
        try {
            setResult(await suggestPrice(toPriceSuggestionRequest(form)));
        } catch (requestError) {
            setError(requestError.message);
        } finally {
            setSaving(false);
        }
    }

    return { form, result, error, saving, updateField, submit };
}
