import { useEffect, useRef, useState } from "react";
import { Link, useOutletContext } from "react-router-dom";
import { getListings } from "../api.js";
import { CATEGORIES } from "../constants.js";
import Flyer from "../components/Flyer.jsx";
import { useBreezeOnScroll } from "../animations.js";

const PAGE_SIZE = 12; // divides by 4, 3 and 2 columns, so full pages have full rows

// The sort options the API understands (GET /listings?sort=...).
const SORTS = [
    { value: "", label: "Title A–Z" },
    { value: "price", label: "Cheapest first" },
    { value: "price-desc", label: "Most expensive first" },
    { value: "discount", label: "Biggest discount" }
];

const NO_FILTERS = { category: "", minPrice: "", maxPrice: "", search: "", sort: "" };

// T4 — The board: Active listings with filters (category, title search, min and max price),
// sorting and pagination. "form" is what the user typed or picked, "filters" is what was applied.
export default function BoardPage() {
    const { members } = useOutletContext();
    const [form, setForm] = useState(NO_FILTERS);
    const [filters, setFilters] = useState(NO_FILTERS);
    const [page, setPage] = useState(1);
    const [data, setData] = useState(null);
    const [error, setError] = useState("");
    const firstLoad = useRef(true); // the "pin in" animation plays only the first time

    // Runs every time the applied filters or the page change.
    useEffect(() => {
        setError("");
        getListings({ ...filters, page, pageSize: PAGE_SIZE })
            .then((result) => setData(result))
            .catch((e) => setError(e.message));
    }, [filters, page]);

    useEffect(() => {
        if (data) firstLoad.current = false;
    }, [data]);

    // New filters always start again from the first page.
    function apply(next) {
        setForm(next);
        setFilters(next);
        setPage(1);
    }

    const change = (field, value) => setForm({ ...form, [field]: value });
    const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

    return (
        <section>
            <div className="filterbar">
                <CategoryStamps value={form.category} onPick={(value) => apply({ ...form, category: value })} />
                <FilterForm form={form} onChange={change} onApply={() => apply(form)} />
                <SortPicker value={form.sort} onPick={(value) => apply({ ...form, sort: value })} />
                {data && (
                    <span className="hint-count">
                        {data.totalCount === 1 ? "1 flyer on the board" : data.totalCount + " flyers on the board"}
                    </span>
                )}
            </div>

            {error && <p className="notice-error" role="alert">{error}</p>}
            {!data && !error && <p className="loading">Pinning up the flyers…</p>}
            {data && (
                <BoardResults data={data} members={members} intro={firstLoad.current}
                              lastPage={page === totalPages} onClear={() => apply(NO_FILTERS)} />
            )}
            {data && totalPages > 1 && <Pager page={page} totalPages={totalPages} onPage={setPage} />}
        </section>
    );
}

// The category "stamps"; the first one ("All") clears the category.
function CategoryStamps({ value, onPick }) {
    const stamps = [{ value: "", label: "All", ink: "var(--ink)" }, ...CATEGORIES];
    return (
        <div className="stamps" aria-label="Category">
            {stamps.map((c, i) => (
                <button key={c.value} type="button" className="stamp"
                        aria-pressed={value === c.value}
                        style={{ "--c": c.ink, "--r": (i % 2 ? 1.2 : -1.4) + "deg" }}
                        onClick={() => onPick(c.value)}>
                    {c.label}
                </button>
            ))}
        </div>
    );
}

// Title search and price range, applied together with the Apply button (or Enter).
function FilterForm({ form, onChange, onApply }) {
    function submit(e) {
        e.preventDefault();
        onApply();
    }

    return (
        <form className="prices" onSubmit={submit}>
            <label htmlFor="search" className="search">Title
                <input id="search" type="search" placeholder="e.g. algebra" value={form.search} onChange={(e) => onChange("search", e.target.value)} />
            </label>
            <label htmlFor="min">From (lei)
                <input id="min" type="number" min="0" placeholder="0" value={form.minPrice} onChange={(e) => onChange("minPrice", e.target.value)} />
            </label>
            <label htmlFor="max">To (lei)
                <input id="max" type="number" min="0" placeholder="any" value={form.maxPrice} onChange={(e) => onChange("maxPrice", e.target.value)} />
            </label>
            <button className="btn btn-ink" type="submit">Apply</button>
        </form>
    );
}

// A new sort order is applied at once.
function SortPicker({ value, onPick }) {
    return (
        <label htmlFor="sort" className="sorter">Sort by
            <select id="sort" value={value} onChange={(e) => onPick(e.target.value)}>
                {SORTS.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
            </select>
        </label>
    );
}

// The flyers of one page; on the last page an empty slot invites the user to make a flyer.
// Hovering a flyer makes it flutter; on a phone, scrolling sends a breeze through all of them.
function BoardResults({ data, members, intro, lastPage, onClear }) {
    const boardRef = useRef(null);
    useBreezeOnScroll(boardRef);

    if (data.items.length === 0) {
        return (
            <div className="empty-note">
                <h2>Nothing pinned here</h2>
                <p>No flyer matches this title, category and price range. Try another word, a wider range or another category.</p>
                <button className="btn btn-ink" type="button" onClick={onClear}>Show every flyer</button>
            </div>
        );
    }

    const nameOf = (id) => (members.find((m) => m.id === id) || {}).name;
    return (
        <div ref={boardRef} className={"board" + (intro ? " intro" : "")}>
            {data.items.map((listing, i) => (
                <Flyer key={listing.id} listing={listing} sellerName={nameOf(listing.sellerId)}
                       to={"/board/" + listing.id} index={i} />
            ))}
            {lastPage && (
                <Link to="/flyer" className="slot">
                    <b>Your flyer could be here</b>
                    <span>Make one in a minute</span>
                </Link>
            )}
        </div>
    );
}

function Pager({ page, totalPages, onPage }) {
    return (
        <nav className="pager" aria-label="Pages">
            <button className="btn" type="button" disabled={page <= 1} onClick={() => onPage(page - 1)}>Previous page</button>
            <span>Page {page} of {totalPages}</span>
            <button className="btn" type="button" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>Next page</button>
        </nav>
    );
}
