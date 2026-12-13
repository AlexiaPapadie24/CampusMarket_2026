import { useEffect, useState } from "react";
import { suggestPrice } from "../api.js";
import { formatPrice } from "../constants.js";

const DELAY_MS = 600; // wait until the user stops typing

// Asks the price model (T6) for a price while the flyer form is filled in.
// The suggestion is only advice: it is used only when the seller presses "Use this price".
export default function SuggestedPrice({ form, onUse }) {
    const [suggestion, setSuggestion] = useState(null);
    const [failed, setFailed] = useState(false);

    const originalPrice = Number(form.originalPrice);
    const ageInMonths = Number(form.ageInMonths);
    const ready = originalPrice > 0 && form.ageInMonths !== "" && Number.isInteger(ageInMonths) && ageInMonths >= 0;

    useEffect(() => {
        setSuggestion(null);
        setFailed(false);
        if (!ready) return undefined;

        const timer = setTimeout(() => {
            suggestPrice({ category: form.category, condition: form.condition, ageInMonths, originalPrice })
                .then(setSuggestion)
                .catch(() => setFailed(true));
        }, DELAY_MS);
        return () => clearTimeout(timer);
    }, [ready, form.category, form.condition, ageInMonths, originalPrice]);

    if (!ready) {
        return <p className="suggest suggest-idle">Fill in the price when new and the age to get a suggested price.</p>;
    }
    if (failed) return <p className="suggest suggest-idle">No price suggestion right now. You can still set your own price.</p>;
    if (!suggestion) return <p className="suggest suggest-idle" aria-live="polite">Asking the price model…</p>;

    return (
        <div className="suggest" aria-live="polite">
            <div>
                <span className="suggest-label">Suggested price</span>
                <b>{formatPrice(suggestion.suggestedPrice)}</b>
                <span className="suggest-range">({formatPrice(suggestion.min)} – {formatPrice(suggestion.max)})</span>
            </div>
            <button className="btn btn-small" type="button" onClick={() => onUse(String(suggestion.suggestedPrice))}>
                Use this price
            </button>
            <small>Advice from the price model. You decide the price.</small>
        </div>
    );
}
