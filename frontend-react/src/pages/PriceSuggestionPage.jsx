import PriceChat from "../components/PriceChat.jsx";
import PriceSuggestionForm from "../components/PriceSuggestionForm.jsx";
import PriceSuggestionResult from "../components/PriceSuggestionResult.jsx";
import { usePriceSuggestion } from "../hooks/usePriceSuggestion.js";

// T6 — The suggested price is guidance; the seller always chooses the asking price.
export default function PriceSuggestionPage() {
    const { form, result, error, saving, updateField, submit } = usePriceSuggestion();

    return (
        <div className="maker">
            <PriceSuggestionForm
                form={form}
                error={error}
                saving={saving}
                onFieldChange={updateField}
                onSubmit={submit}
            />
            <PriceSuggestionResult result={result} />
            <PriceChat result={result} />
        </div>
    );
}
