import { useState } from "react";
import { Link } from "react-router-dom";
import { suggestPrice } from "../api.js";
import PriceChat from "../components/PriceChat.jsx";
import { CATEGORIES, CONDITIONS, formatPrice } from "../constants.js";

const EMPTY_FORM = {
    category: "Textbooks",
    condition: "Good",
    ageInMonths: "",
    originalPrice: ""
};

// T6 — Price guide. The suggestion is advisory: the seller still sets the asking price.
export default function PriceSuggestionPage() {
    const [form, setForm] = useState(EMPTY_FORM);
    const [result, setResult] = useState(null);
    const [error, setError] = useState("");
    const [saving, setSaving] = useState(false);

    function change(field, value) {
        setForm((current) => ({ ...current, [field]: value }));
    }

    function validationMessage() {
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

    async function askForPrice(event) {
        event.preventDefault();
        setError("");
        setResult(null);

        const message = validationMessage();
        if (message) {
            setError(message);
            return;
        }

        setSaving(true);
        try {
            const suggestion = await suggestPrice({
                category: form.category,
                condition: form.condition,
                ageInMonths: Number(form.ageInMonths),
                originalPrice: Number(form.originalPrice)
            });
            setResult(suggestion);
        } catch (err) {
            setError(err.message);
        } finally {
            setSaving(false);
        }
    }

    return (
        <div className="maker">
            <form className="maker-form" onSubmit={askForPrice} noValidate aria-busy={saving}>
                <h2>What is a fair price?</h2>
                <p>
                    Tell us about the item and we will show an indicative asking price.
                    This is only a guideline: <strong>you decide the final price</strong>.
                </p>
                {error && <p className="form-error" role="alert">{error}</p>}

                <label className="field" htmlFor="price-category">Category
                    <select id="price-category" value={form.category}
                            onChange={(event) => change("category", event.target.value)}>
                        {CATEGORIES.map((category) => (
                            <option key={category.value} value={category.value}>{category.label}</option>
                        ))}
                    </select>
                </label>

                <div className="field">
                    <span id="price-condition-label">Condition</span>
                    <div className="conds" role="group" aria-labelledby="price-condition-label">
                        {CONDITIONS.map((condition) => (
                            <button key={condition} type="button"
                                    aria-pressed={form.condition === condition}
                                    onClick={() => change("condition", condition)}>
                                {condition}
                            </button>
                        ))}
                    </div>
                </div>

                <label className="field" htmlFor="price-age">Age in months
                    <input id="price-age" type="number" min="0" max="600" step="1"
                           placeholder="18"
                           value={form.ageInMonths}
                           onChange={(event) => change("ageInMonths", event.target.value)} />
                </label>

                <label className="field" htmlFor="price-original">Price when new (lei)
                    <input id="price-original" type="number" min="0" step="0.01"
                           placeholder="210"
                           value={form.originalPrice}
                           onChange={(event) => change("originalPrice", event.target.value)} />
                </label>

                <div className="maker-actions">
                    <button className="btn btn-ink" type="submit" disabled={saving}>
                        {saving ? "Checking…" : "Get suggestion"}
                    </button>
                    <Link className="btn" to="/flyer">Make a flyer</Link>
                </div>
            </form>

            <div className="maker-preview">
                <p className="preview-label">The guide’s answer</p>
                {result ? (
                    <section className="price-guide-result" aria-live="polite">
                        <p className="eyebrow">Suggested asking price</p>
                        <p className="price-guide-amount">{formatPrice(result.suggestedPrice)}</p>

                        <dl className="price-guide-facts">
                            <div>
                                <dt>Range</dt>
                                <dd>{formatPrice(result.min)} – {formatPrice(result.max)}</dd>
                            </div>
                            <div>
                                <dt>Margin (±RMSE)</dt>
                                <dd>±{formatPrice(result.rmse)}</dd>
                            </div>
                            <div>
                                <dt>Mode</dt>
                                <dd>
                                    <span className={"price-badge " + (result.mode === "model" ? "price-badge-model" : "price-badge-baseline")}>
                                        {result.mode === "model" ? "Model" : "Baseline"}
                                    </span>
                                </dd>
                            </div>
                        </dl>

                        <p className="price-guide-source">
                            {result.mode === "model"
                                ? "Estimated by the ML.NET FastTree model trained on sold listings; the range uses the RMSE measured on its test set."
                                : result.sampleSize > 0
                                    ? `Based on ${result.sampleSize} comparable ${result.sampleSize === 1 ? "listing" : "listings"} in this category, adjusted for condition and age.`
                                    : "No comparable sales yet; using the condition and age baseline."}
                        </p>
                        <p className="price-guide-disclaimer">
                            This suggestion is not a valuation and never changes your listing automatically.
                            Use it as a reference, then set the asking price you consider fair.
                        </p>
                    </section>
                ) : (
                    <div className="price-guide-placeholder">
                        <p>Fill in the form and press <b>Get suggestion</b>.</p>
                        <p>Changing the condition changes the suggestion, even when there are comparable prices.</p>
                    </div>
                )}
            </div>

            <PriceChat result={result} />
        </div>
    );
}
