import { useCallback, useEffect, useState } from "react";
import { Link, useNavigate, useOutletContext } from "react-router-dom";
import { confirmSale, deleteListing, getListings, publishListing, unpublishListing } from "../api.js";
import { categoryOf, flyerLook, formatPrice } from "../constants.js";
import Toast from "../components/Toast.jsx";

const REFRESH_MS = 5000;

// The four columns follow the listing lifecycle: Draft -> Active -> Reserved -> Sold.
const LANES = [
    { status: "Draft", title: "Drafts", hint: "Only you can see these.", color: "var(--ink-soft)" },
    { status: "Active", title: "On the board", hint: "Everyone can see and reserve these.", color: "var(--green)" },
    { status: "Reserved", title: "Reserved", hint: "A buyer holds it for 48 hours.", color: "var(--orange)" },
    { status: "Sold", title: "Sold", hint: "Done. Nice one.", color: "var(--ink)" }
];

// T5 — My stall: the signed-in member's listings, with the actions each status allows:
//   Draft -> Edit, Pin to board (publish), Delete   Active -> Edit, Take down (back to Draft), Delete
//   Reserved -> Confirm sale (with SoldPrice)        Sold -> nothing
// The API knows the seller from the auth cookie and checks the rules anyway; the buttons only show what makes sense.
export default function StallPage() {
    const { memberId } = useOutletContext();
    const [listings, setListings] = useState([]);
    const [moved, setMoved] = useState(null); // the card that just changed column (gets the pin animation)
    const [toast, setToast] = useState({ text: "", kind: "" });

    const load = useCallback(async () => {
        if (!memberId) return;
        try {
            const data = await getListings({ sellerId: memberId, pageSize: 100 });
            setListings(data.items);
        } catch (e) {
            setToast({ text: e.message, kind: "error" });
        }
    }, [memberId]);

    useEffect(() => {
        setListings([]);
        void load(); // load() shows its own errors
    }, [load]);

    // A buyer can reserve one of my flyers at any moment (from another account),
    // so the stall reloads every few seconds and when I come back to this tab.
    useEffect(() => {
        if (!memberId) return undefined;
        const timer = setInterval(() => void load(), REFRESH_MS);
        const onFocus = () => void load();
        window.addEventListener("focus", onFocus);
        return () => {
            clearInterval(timer);
            window.removeEventListener("focus", onFocus);
        };
    }, [memberId, load]);

    // Runs one action, shows the API error (400/403/404/409) or a success message, then reloads.
    async function run(id, action, successText) {
        try {
            await action();
            setMoved(id);
            setToast({ text: successText, kind: "" });
        } catch (e) {
            setToast({ text: e.message, kind: "error" });
        }
        await load();
    }

    if (!memberId) {
        return (
            <div className="empty-note">
                <h2>Sign in first</h2>
                <p>Your stall shows the flyers you are selling, so we need to know who you are.</p>
                <Link to="/login" className="btn btn-ink">Sign in</Link>
            </div>
        );
    }

    return (
        <section>
            <div className="stall-head">
                <div>
                    <h2>My stall</h2>
                    <p>Your flyers move left to right: write a draft, pin it on the board, wait for someone to reserve it, then confirm the sale.</p>
                </div>
                <Link to="/flyer" className="btn btn-ink">Make a flyer</Link>
            </div>

            <div className="lanes">
                {LANES.map((lane, index) => (
                    <Lane key={lane.status} lane={lane} step={index + 1} moved={moved} run={run}
                          items={listings.filter((l) => l.status === lane.status)} />
                ))}
            </div>

            <Toast text={toast.text} kind={toast.kind} onDone={() => setToast({ text: "", kind: "" })} />
        </section>
    );
}

// One column of the stall.
function Lane({ lane, step, items, moved, run }) {
    return (
        <div className="lane" style={{ "--lc": lane.color }}>
            <h3>
                <span className="lane-name"><span className="step">{step}</span>{lane.title}</span>
                <small>{items.length}</small>
            </h3>
            <p>{lane.hint}</p>

            <div className="lane-list">
                {items.length === 0 && <div className="nothing">Nothing here yet</div>}
                {items.map((listing) => (
                    <StallCard key={listing.id} listing={listing} arrived={listing.id === moved} run={run} />
                ))}
            </div>
        </div>
    );
}

// One small card with the buttons its status allows.
function StallCard({ listing, arrived, run }) {
    const navigate = useNavigate();
    const category = categoryOf(listing.category);
    const editable = listing.status === "Draft" || listing.status === "Active";

    return (
        <article className={"mini" + (arrived ? " arrived" : "")}
                 style={{ "--c": category.ink, "--tilt": flyerLook(listing.id).tilt }}>
            <h4>{listing.title}</h4>
            <div className="row">
                <span>{category.label}, {listing.condition}</span>
                <b>{formatPrice(listing.askingPrice)}</b>
            </div>

            <div className="acts">
                {editable && (
                    <button className="btn btn-small" type="button" onClick={() => navigate("/flyer/" + listing.id)}>Edit</button>
                )}
                {listing.status === "Draft" && (
                    <button className="btn btn-small btn-ink" type="button"
                            onClick={() => run(listing.id, () => publishListing(listing.id), "Pinned to the board. Everyone can see it now.")}>
                        Pin to board
                    </button>
                )}
                {listing.status === "Active" && (
                    <button className="btn btn-small" type="button"
                            onClick={() => run(listing.id, () => unpublishListing(listing.id), "Taken down. It is a draft again, only you can see it.")}>
                        Take down
                    </button>
                )}
                {editable && (
                    <button className="btn btn-small btn-danger" type="button"
                            onClick={() => run(listing.id, () => deleteListing(listing.id), "Deleted.")}>
                        Delete
                    </button>
                )}
                {listing.status === "Reserved" && <SaleForm listing={listing} run={run} />}
            </div>
        </article>
    );
}

// "Sold for" + "Confirm sale" for a reserved listing. The price starts at the asking price.
function SaleForm({ listing, run }) {
    const [price, setPrice] = useState(String(listing.askingPrice));

    function submit(e) {
        e.preventDefault();
        void run(listing.id, () => confirmSale(listing.id, Number(price)), "Sale confirmed.");
    }

    return (
        <form className="sale" onSubmit={submit}>
            <label htmlFor={"sold-" + listing.id}>Sold for (lei)
                <input id={"sold-" + listing.id} type="number" min="0" step="0.01"
                       value={price} onChange={(e) => setPrice(e.target.value)} />
            </label>
            <button className="btn btn-small btn-ink" type="submit">Confirm sale</button>
        </form>
    );
}
