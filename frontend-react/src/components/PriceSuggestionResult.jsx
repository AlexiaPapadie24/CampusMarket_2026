import { formatPrice } from "../constants.js";
import { getPriceSuggestionExplanation } from "../priceGuide/priceSuggestionForm.js";

export default function PriceSuggestionResult({ result }) {
    return (
        <div className="maker-preview">
            <p className="preview-label">The guide’s answer</p>
            {result ? <PriceResult result={result} /> : <PricePlaceholder />}
        </div>
    );
}

function PriceResult({ result }) {
    const modeLabel = result.mode === "model" ? "Model" : "Baseline";
    const modeClass = result.mode === "model" ? "model" : "baseline";

    return (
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
                    <dd><span className={`price-badge price-badge-${modeClass}`}>{modeLabel}</span></dd>
                </div>
            </dl>

            <p className="price-guide-source">{getPriceSuggestionExplanation(result)}</p>
            <p className="price-guide-disclaimer">
                This suggestion is not a valuation and never changes your listing automatically.
                Use it as a reference, then set the asking price you consider fair.
            </p>
        </section>
    );
}

function PricePlaceholder() {
    return (
        <div className="price-guide-placeholder">
            <p>Fill in the form and press <b>Get suggestion</b>.</p>
            <p>Changing the condition changes the suggestion, even when there are comparable prices.</p>
        </div>
    );
}
