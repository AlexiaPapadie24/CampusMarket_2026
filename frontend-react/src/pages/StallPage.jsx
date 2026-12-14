import { useCallback, useEffect, useState } from "react";
import { Link, useNavigate, useOutletContext } from "react-router-dom";
import { confirmSale, deleteListing, getListings, getMyOffers, publishListing, unpublishListing } from "../api.js";
import { CATEGORIES, categoryOf, flyerLook, formatPrice } from "../constants.js";
import Toast from "../components/Toast.jsx";
import ConfirmDialog from "../components/ConfirmDialog.jsx";
import StallOffers from "../components/StallOffers.jsx";
import { paperConfetti, stampAndFly, stickyNote } from "../animations.js";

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
// Offers from buyers show under the Active cards (accept / decline / counter).
// Delete asks first; Confirm sale stamps the card SOLD; the first sale ever gets confetti.
// The API knows the seller from the auth cookie and checks the rules anyway; the buttons only show what makes sense.
export default function StallPage() {
    const { memberId, members } = useOutletContext();
    const [listings, setListings] = useState([]);
    const [offers, setOffers] = useState([]);
    const [toDelete, setToDelete] = useState(null); // the listing waiting for "Delete it?"
    const [moved, setMoved] = useState(null); // the card that just changed column (gets the pin animation)
    const [toast, setToast] = useState({ text: "", kind: "" });

    const load = useCallback(async () => {
        if (!memberId) return;
        try {
            const [data, myOffers] = await Promise.all([
                getListings({ sellerId: memberId, pageSize: 100 }),
                getMyOffers()
            ]);
            setListings(data.items);
            setOffers(myOffers.filter((o) => o.sellerId === memberId));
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

    // Confirm sale: the API first; only when it said yes, the stamp and the flight to the Sold column.
    async function sell(listing, price) {
        const firstSale = !listings.some((l) => l.status === "Sold");
        try {
            await confirmSale(listing.id, price);
        } catch (e) {
            setToast({ text: e.message, kind: "error" });
            return;
        }
        await stampAndFly(document.querySelector(`[data-card="${listing.id}"]`), document.querySelector(".lane-sold"));
        setMoved(listing.id);
        setToast({ text: "Sale confirmed.", kind: "" });
        if (firstSale) {
            paperConfetti(CATEGORIES.map((c) => c.ink)); // the category colours, e.g. "var(--blue)"
            stickyNote("First sale!");
        }
        await load();
    }

    function confirmDelete() {
        const listing = toDelete;
        setToDelete(null);
        void run(listing.id, () => deleteListing(listing.id), "Deleted.");
    }

    const buyerName = (id) => (members.find((m) => m.id === id) || {}).name || "A buyer";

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
                    <Lane key={lane.status} lane={lane} step={index + 1} moved={moved}
                          actions={{ run, sell, askDelete: setToDelete, offers, buyerName }}
                          items={listings.filter((l) => l.status === lane.status)} />
                ))}
            </div>

            {toDelete && (
                <ConfirmDialog title="Delete this flyer?"
                               text={`"${toDelete.title}" will be gone for good. This cannot be undone.`}
                               confirmLabel="Delete" onConfirm={confirmDelete} onCancel={() => setToDelete(null)} />
            )}

            <Toast text={toast.text} kind={toast.kind} onDone={() => setToast({ text: "", kind: "" })} />
        </section>
    );
}

// One column of the stall.
function Lane({ lane, step, items, moved, actions }) {
    return (
        <div className={"lane lane-" + lane.status.toLowerCase()} style={{ "--lc": lane.color }}>
            <h3>
                <span className="lane-name"><span className="step">{step}</span>{lane.title}</span>
                <small>{items.length}</small>
            </h3>
            <p>{lane.hint}</p>

            <div className="lane-list">
                {items.length === 0 && <div className="nothing">Nothing here yet</div>}
                {items.map((listing) => (
                    <StallCard key={listing.id} listing={listing} arrived={listing.id === moved} actions={actions} />
                ))}
            </div>
        </div>
    );
}

// One small card with the buttons its status allows.
function StallCard({ listing, arrived, actions }) {
    const { run, sell, askDelete, offers, buyerName } = actions;
    const navigate = useNavigate();
    const category = categoryOf(listing.category);
    const editable = listing.status === "Draft" || listing.status === "Active";
    const listingOffers = offers.filter((o) => o.listingId === listing.id);
    const deal = listingOffers.find((o) => o.status === "Accepted");

    return (
        <article data-card={listing.id} className={"mini" + (arrived ? " arrived" : "")}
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
                            onClick={() => askDelete(listing)}>
                        Delete
                    </button>
                )}
                {listing.status === "Reserved" && <SaleForm listing={listing} agreedPrice={deal?.agreedPrice} sell={sell} />}
            </div>
            {listing.status === "Reserved" && deal && (
                <p className="offer-note">Agreed with {buyerName(deal.buyerId)}: {formatPrice(deal.agreedPrice)}</p>
            )}
            {listing.status === "Active" && (
                <StallOffers listing={listing} offers={listingOffers} buyerName={buyerName} run={run} />
            )}
        </article>
    );
}

// "Sold for" + "Confirm sale" for a reserved listing.
// The price starts at the price agreed in an offer, or else at the asking price.
function SaleForm({ listing, agreedPrice, sell }) {
    const [price, setPrice] = useState(String(agreedPrice ?? listing.askingPrice));

    function submit(e) {
        e.preventDefault();
        void sell(listing, Number(price));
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
