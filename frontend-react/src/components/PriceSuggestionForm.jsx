import { Link } from "react-router-dom";
import { CATEGORIES, CONDITIONS } from "../constants.js";

export default function PriceSuggestionForm({ form, error, saving, onFieldChange, onSubmit }) {
    return (
        <form className="maker-form" onSubmit={onSubmit} noValidate aria-busy={saving}>
            <h2>What is a fair price?</h2>
            <p>
                Tell us about the item and we will show an indicative asking price.
                This is only a guideline: <strong>you decide the final price</strong>.
            </p>
            {error && <p className="form-error" role="alert">{error}</p>}

            <label className="field" htmlFor="price-category">Category
                <select
                    id="price-category"
                    value={form.category}
                    onChange={(event) => onFieldChange("category", event.target.value)}
                >
                    {CATEGORIES.map((category) => (
                        <option key={category.value} value={category.value}>{category.label}</option>
                    ))}
                </select>
            </label>

            <div className="field">
                <span id="price-condition-label">Condition</span>
                <div className="conds" role="group" aria-labelledby="price-condition-label">
                    {CONDITIONS.map((condition) => (
                        <button
                            key={condition}
                            type="button"
                            aria-pressed={form.condition === condition}
                            onClick={() => onFieldChange("condition", condition)}
                        >
                            {condition}
                        </button>
                    ))}
                </div>
            </div>

            <label className="field" htmlFor="price-age">Age in months
                <input
                    id="price-age"
                    type="number"
                    min="0"
                    max="600"
                    step="1"
                    placeholder="18"
                    value={form.ageInMonths}
                    onChange={(event) => onFieldChange("ageInMonths", event.target.value)}
                />
            </label>

            <label className="field" htmlFor="price-original">Price when new (lei)
                <input
                    id="price-original"
                    type="number"
                    min="0"
                    step="0.01"
                    placeholder="210"
                    value={form.originalPrice}
                    onChange={(event) => onFieldChange("originalPrice", event.target.value)}
                />
            </label>

            <div className="maker-actions">
                <button className="btn btn-ink" type="submit" disabled={saving}>
                    {saving ? "Checking…" : "Get suggestion"}
                </button>
                <Link className="btn" to="/flyer">Make a flyer</Link>
            </div>
        </form>
    );
}
