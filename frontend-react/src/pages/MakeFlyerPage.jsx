import { useEffect, useState } from "react";
import { useNavigate, useOutletContext, useParams } from "react-router-dom";
import { createListing, getListing, updateListing } from "../api.js";
import { CATEGORIES, CONDITIONS } from "../constants.js";
import Flyer from "../components/Flyer.jsx";
import SuggestedPrice from "../components/SuggestedPrice.jsx";

const EMPTY_FORM = { title: "", category: "Textbooks", condition: "Good", originalPrice: "", askingPrice: "", ageInMonths: "" };

// The form keeps what was typed (text); the API wants numbers.
const toRequestBody = (form) => ({
    title: form.title,
    category: form.category,
    condition: form.condition,
    originalPrice: Number(form.originalPrice),
    askingPrice: Number(form.askingPrice),
    ageInMonths: Number(form.ageInMonths)
});

const toForm = (listing) => ({
    title: listing.title,
    category: listing.category,
    condition: listing.condition,
    originalPrice: listing.originalPrice,
    askingPrice: listing.askingPrice,
    ageInMonths: listing.ageInMonths
});

function saveLabel(saving, isEdit) {
    if (saving) return "Saving…";
    return isEdit ? "Save changes" : "Save draft";
}

// T5 — One form for both cases, with a live preview of the flyer next to it:
//   /flyer      -> POST /listings      (creates a draft)
//   /flyer/:id  -> PUT  /listings/{id} (edits an existing listing)
export default function MakeFlyerPage() {
    const { id } = useParams();
    const isEdit = Boolean(id);
    const { memberId, members } = useOutletContext();
    const navigate = useNavigate();

    const [form, setForm] = useState(EMPTY_FORM);
    const [error, setError] = useState("");
    const [saving, setSaving] = useState(false);

    // In edit mode fill the form with the current values; otherwise start empty.
    useEffect(() => {
        setError("");
        if (!isEdit) {
            setForm(EMPTY_FORM);
            return;
        }
        getListing(id)
            .then((listing) => setForm(toForm(listing)))
            .catch((e) => setError(e.message));
    }, [id, isEdit]);

    const change = (field, value) => setForm({ ...form, [field]: value });

    async function save(e) {
        e.preventDefault();
        setError("");
        if (!isEdit && !memberId) {
            setError("Sign in first, so the flyer knows who is selling.");
            return;
        }

        setSaving(true);
        try {
            const body = toRequestBody(form);
            if (isEdit) await updateListing(id, body);
            else await createListing(body);
            navigate("/stall");
        } catch (err) {
            setError(err.message); // e.g. 400 "Asking price must be greater than zero."
        } finally {
            setSaving(false);
        }
    }

    const myName = (members.find((m) => m.id === memberId) || {}).name;

    return (
        <div className="maker">
            <form className="maker-form" onSubmit={save} noValidate>
                <h2>{isEdit ? "Edit your flyer" : "Make a flyer"}</h2>
                <p>{isEdit ? "Changes show up on the board straight away." : "It starts as a draft that only you can see."}</p>
                {error && <p className="form-error" role="alert">{error}</p>}

                <FlyerFields form={form} onChange={change} />
                <SuggestedPrice form={form} onUse={(price) => change("askingPrice", price)} />

                <div className="maker-actions">
                    <button className="btn btn-ink" type="submit" disabled={saving}>{saveLabel(saving, isEdit)}</button>
                    <button className="btn" type="button" onClick={() => navigate("/stall")}>Cancel</button>
                </div>
            </form>

            <div className="maker-preview">
                <p className="preview-label">Your flyer, as students will see it</p>
                <Flyer listing={{ ...form, id: id || "preview" }} sellerName={myName} />
            </div>
        </div>
    );
}

// The inputs of the flyer form.
function FlyerFields({ form, onChange }) {
    return (
        <>
            <label className="field wide" htmlFor="f-title">What are you selling?
                <input id="f-title" maxLength={120} placeholder="Linear Algebra, 5th edition"
                       value={form.title} onChange={(e) => onChange("title", e.target.value)} />
            </label>

            <label className="field" htmlFor="f-category">Category
                <select id="f-category" value={form.category} onChange={(e) => onChange("category", e.target.value)}>
                    {CATEGORIES.map((c) => <option key={c.value} value={c.value}>{c.label}</option>)}
                </select>
            </label>

            <div className="field">
                <span id="condition-label">Condition</span>
                <div className="conds" role="group" aria-labelledby="condition-label">
                    {CONDITIONS.map((c) => (
                        <button key={c} type="button" aria-pressed={form.condition === c} onClick={() => onChange("condition", c)}>{c}</button>
                    ))}
                </div>
            </div>

            <label className="field" htmlFor="f-original">Price when new (lei)
                <input id="f-original" type="number" min="0" step="0.01" placeholder="210"
                       value={form.originalPrice} onChange={(e) => onChange("originalPrice", e.target.value)} />
            </label>

            <label className="field" htmlFor="f-asking">Your price (lei)
                <input id="f-asking" type="number" min="0" step="0.01" placeholder="85"
                       value={form.askingPrice} onChange={(e) => onChange("askingPrice", e.target.value)} />
            </label>

            <label className="field" htmlFor="f-age">Age (months)
                <input id="f-age" type="number" min="0" step="1" placeholder="18"
                       value={form.ageInMonths} onChange={(e) => onChange("ageInMonths", e.target.value)} />
            </label>
        </>
    );
}
