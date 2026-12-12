import { formatPrice } from "./constants.js";

// A small, deterministic helper for the price-guide popup. It does not call an LLM: the answers
// explain the same model/fallback behaviour that the price page shows.
export const PRICE_CHAT_GREETING =
    "Hi! I’m the price guide helper. Ask me how the suggestion is calculated, what the range means, or what the fallback does.";

export const PRICE_CHAT_QUICK_REPLIES = [
    "How is it calculated?",
    "What does the range mean?",
    "What is baseline?",
    "Can I trust it?"
];

const HELP =
    "I can explain how the suggestion is calculated, what the range and ±RMSE mean, the model and baseline modes, how condition and age affect the price, or the current suggestion. Tap a quick question or type your own.";

function normalize(value) {
    return String(value || "")
        .toLowerCase()
        .normalize("NFD")
        .replace(/[\u0300-\u036f]/g, "")
        .replace(/[^a-z0-9\s+%-]/g, " ")
        .replace(/\s+/g, " ")
        .trim();
}

function mentions(text, ...needles) {
    return needles.some((needle) => text.includes(needle));
}

function currentSuggestion(result) {
    if (!result || result.suggestedPrice === null || result.suggestedPrice === undefined) {
        return "There is no suggestion yet. Fill in the category, condition, age and price when new, then press “Get suggestion”.";
    }

    const source = result.mode === "model" ? "the ML model" : "the baseline fallback";
    return `The current suggestion is ${formatPrice(result.suggestedPrice)}, with a range of ${formatPrice(result.min)} – ${formatPrice(result.max)}. It came from ${source}.`;
}

export function answerPriceQuestion(question, context = {}) {
    const text = normalize(question);

    if (!text) return HELP;
    if (/^(thanks|thank you|thx|gracias|multumesc)\b/.test(text)) {
        return "You’re welcome. Ask another question whenever you need a hand with the price guide.";
    }
    if (/^(hi|hello|hey|hola|buenas)\b/.test(text)) {
        return "Hi! I’m the price guide helper. I can explain the suggestion, the range, the model and the fallback. What would you like to know?";
    }
    if (mentions(text, "help", "what can you do", "options", "ayuda")) return HELP;

    if (mentions(text, "range", "rmse", "margin", "minimum", "maximum", "interval", "rango")) {
        return "The range is the suggested price plus or minus the margin (±RMSE). The margin comes from the model’s error on its test set: a smaller value means its past estimates were closer together. The range is a guide, not a guarantee.";
    }

    if (mentions(text, "baseline", "fallback", "comparable")) {
        return "Baseline means the ML model could not answer, so the app used real data instead: comparable sold prices first, then active asking prices, and finally a formula based on the original price, condition and age.";
    }

    if (mentions(text, "trust", "accurate", "accuracy", "reliable", "guarantee", "valuation", "worth")) {
        return "Use it as a reference, not a valuation. The model is trained on sold listings and the page shows its test error, but you still decide the final asking price. The suggestion never changes a listing automatically.";
    }

    if (mentions(text, "condition", "new", "good", "worn", "stare")) {
        return "Condition matters: New is worth more than Good, and Worn is worth less. The fallback also adjusts comparable prices to the condition you choose, so changing it can move the suggestion.";
    }

    if (mentions(text, "age", "month", "months", "old", "vechime")) {
        return "Older items usually get a lower suggestion. Both the model and the fallback take the age in months into account.";
    }

    if (mentions(text, "original", "when new", "price when new", "new price")) {
        return "The price when new anchors the estimate. A more expensive item when new normally keeps a higher resale value, but condition and age still reduce it.";
    }

    if (mentions(text, "model", "train", "machine learning", "ml.net", "fasttree", "calculate", "calculated", "how does it work", "how it works", "algorithm")) {
        return "The app asks an ML.NET FastTree model trained on sold listings. It uses the category, condition, age and price when new, predicts a sold price in log space, and the API converts that back to lei. If the model is unavailable, the fallback handles the answer.";
    }

    if (mentions(text, "different", "change", "why", "de ce")) {
        return "The suggestion changes with category, condition, age and price when new. Even a condition change can move it, because the guide adjusts comparable prices before averaging them.";
    }

    if (mentions(text, "suggestion", "suggested", "result", "current", "my price", "what price")) {
        return currentSuggestion(context.result);
    }

    return HELP;
}
