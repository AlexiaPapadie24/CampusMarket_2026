// API enum values (Category, Condition) and how the board shows them.

// Each category has its own "ink" colour (see the --blue, --green… tokens in styles.css).
export const CATEGORIES = [
    { value: "Textbooks", label: "Textbooks", ink: "var(--blue)" },
    { value: "ProblemSets", label: "Problem sets", ink: "var(--green)" },
    { value: "Laptops", label: "Laptops", ink: "var(--pink)" },
    { value: "LabEquipment", label: "Lab gear", ink: "var(--orange)" },
    { value: "Other", label: "Other", ink: "var(--purple)" }
];

export const CONDITIONS = ["New", "Good", "Worn"];

export function categoryOf(value) {
    return CATEGORIES.find((c) => c.value === value) || CATEGORIES[4];
}

export function formatPrice(value) {
    if (value === null || value === undefined || value === "") return "? lei";
    return Number(value).toLocaleString("ro-RO", { maximumFractionDigits: 2 }) + " lei";
}

// How much cheaper than new, in percent (0 when we cannot tell).
export function discount(askingPrice, originalPrice) {
    const asking = Number(askingPrice);
    const original = Number(originalPrice);
    if (!(asking > 0) || !(original > 0)) return 0;
    return Math.round((1 - asking / original) * 100);
}

// A small number made from the id, so each flyer always gets the same tilt, paper and pin.
function hash(id) {
    let h = 7;
    for (const ch of String(id)) h = (h * 31 + ch.charCodeAt(0)) % 9973;
    return h;
}

const PAPERS = ["", "", "paper-yellow", "", "paper-pink", "", "paper-blue", "paper-green"];

export function flyerLook(id) {
    const h = hash(id);
    return {
        tilt: ((h % 7) - 3) * 0.7 + "deg",
        paper: PAPERS[h % PAPERS.length],
        tape: h % 3 === 0 // tape instead of a pin
    };
}
