import { useEffect, useRef, useState } from "react";
import { Link, useOutletContext } from "react-router-dom";
import { getListings } from "../api.js";
import { CATEGORIES } from "../constants.js";
import Flyer from "../components/Flyer.jsx";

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
// sorting and pagination.
export default function BoardPage() {
    const { members } = useOutletContext();

    const [category, setCategory] = useState("");
    const [minPrice, setMinPrice] = useState("");
    const [maxPrice, setMaxPrice] = useState("");
    const [search, setSearch] = useState("");
    const [sort, setSort] = useState("");
    const [filters, setFilters] = useState(NO_FILTERS); // the applied filters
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

    function pickCategory(value) {
        setCategory(value);
        setPage(1); // new filters always start from the first page
        setFilters({ category: value, minPrice, maxPrice, search, sort });
    }

    // The search box and the prices are applied together, with the Apply button (or Enter).
    function applyForm(e) {
        e.preventDefault();
        setPage(1);
        setFilters({ category, minPrice, maxPrice, search, sort });
    }

    // A new sort order is applied at once.
    function pickSort(value) {
        setSort(value);
        setPage(1);
        setFilters({ category, minPrice, maxPrice, search, sort: value });
    }

    function clearFilters() {
        setCategory("");
        setMinPrice("");
        setMaxPrice("");
        setSearch("");
        setSort("");
        setPage(1);
        setFilters(NO_FILTERS);
    }

    const nameOf = (id) => (members.find((m) => m.id === id) || {}).name;
    const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;
    const stamps = [{ value: "", label: "All", ink: "var(--ink)" }, ...CATEGORIES];

    return (
        <section>
            <div className="filterbar">
                <div className="stamps" aria-label="Category">
                    {stamps.map((c, i) => (
                        <button key={c.value} type="button" className="stamp"
                                aria-pressed={category === c.value}
                                style={{ "--c": c.ink, "--r": (i % 2 ? 1.2 : -1.4) + "deg" }}
                                onClick={() => pickCategory(c.value)}>
                            {c.label}
                        </button>
                    ))}
                </div>

                <form className="prices" onSubmit={applyForm}>
                    <label htmlFor="search" className="search">Title
                        <input id="search" type="search" placeholder="e.g. algebra" value={search} onChange={(e) => setSearch(e.target.value)} />
                    </label>
                    <label htmlFor="min">From (lei)
                        <input id="min" type="number" min="0" placeholder="0" value={minPrice} onChange={(e) => setMinPrice(e.target.value)} />
                    </label>
                    <label htmlFor="max">To (lei)
                        <input id="max" type="number" min="0" placeholder="any" value={maxPrice} onChange={(e) => setMaxPrice(e.target.value)} />
                    </label>
                    <button className="btn btn-ink" type="submit">Apply</button>
                </form>

                <label htmlFor="sort" className="sorter">Sort by
                    <select id="sort" value={sort} onChange={(e) => pickSort(e.target.value)}>
                        {SORTS.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
                    </select>
                </label>

                {data && (
                    <span className="hint-count">
                        {data.totalCount === 1 ? "1 flyer on the board" : data.totalCount + " flyers on the board"}
                    </span>
                )}
            </div>

            {error && <p className="notice-error" role="alert">{error}</p>}
            {!data && !error && <p className="loading">Pinning up the flyers…</p>}

            {data && data.items.length === 0 && (
                <div className="empty-note">
                    <h2>Nothing pinned here</h2>
                    <p>No flyer matches this title, category and price range. Try another word, a wider range or another category.</p>
                    <button className="btn btn-ink" type="button" onClick={clearFilters}>Show every flyer</button>
                </div>
            )}

            {data && data.items.length > 0 && (
                <div className={"board" + (firstLoad.current ? " intro" : "")}>
                    {data.items.map((listing, i) => (
                        <Flyer key={listing.id} listing={listing} sellerName={nameOf(listing.sellerId)}
                               to={"/board/" + listing.id} index={i} />
                    ))}
                    {page === totalPages && (
                        <Link to="/flyer" className="slot">
                            <b>Your flyer could be here</b>
                            <span>Make one in a minute</span>
                        </Link>
                    )}
                </div>
            )}

            {data && totalPages > 1 && (
                <nav className="pager" aria-label="Pages">
                    <button className="btn" type="button" disabled={page <= 1} onClick={() => setPage(page - 1)}>Previous page</button>
                    <span>Page {page} of {totalPages}</span>
                    <button className="btn" type="button" disabled={page >= totalPages} onClick={() => setPage(page + 1)}>Next page</button>
                </nav>
            )}
        </section>
    );
}
