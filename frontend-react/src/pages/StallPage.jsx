import { useEffect, useState } from "react";
import { Link, useNavigate, useOutletContext } from "react-router-dom";
import { confirmSale, deleteListing, getListings, publishListing, unpublishListing } from "../api.js";
import { categoryOf, flyerLook, formatPrice } from "../constants.js";
import Toast from "../components/Toast.jsx";

// The four columns follow the listing lifecycle: Draft -> Active -> Reserved -> Sold.
const LANES = [
    { status: "Draft", title: "Drafts", hint: "Only you can see these.", color: "var(--ink-soft)" },
    { status: "Active", title: "On the board", hint: "Everyone can see and reserve these.", color: "var(--green)" },
    { status: "Reserved", title: "Reserved", hint: "A buyer holds it for 48 hours.", color: "var(--orange)" },
    { status: "Sold", title: "Sold", hint: "Done. Nice one.", color: "var(--ink)" }
];

// T5 — My stall: the current member's listings, with the actions each status allows:
//   Draft -> Edit, Pin to board (publish), Delete   Active -> Edit, Take down (back to Draft), Delete
//   Reserved -> Confirm sale (with SoldPrice)        Sold -> nothing
// The API checks the rules anyway; the buttons only show what makes sense.
export default function StallPage() {
    const { memberId } = useOutletContext();
    const navigate = useNavigate();

    const [listings, setListings] = useState([]);
    const [soldPrices, setSoldPrices] = useState({}); // listingId -> price typed for "Confirm sale"
    const [moved, setMoved] = useState(null);           // the card that just changed column (gets the pin animation)
    const [toast, setToast] = useState({ text: "", kind: "" });

    async function load() {
        if (!memberId) return;
        try {
            const data = await getListings({ sellerId: memberId, pageSize: 100 });
            setListings(data.items);
        } catch (e) {
            setToast({ text: e.message, kind: "error" });
        }
    }

    useEffect(() => {
        setListings([]);
        void load(); // load() shows its own errors
    }, [memberId]);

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

    function submitSale(e, listing) {
        e.preventDefault();
        const price = Number(soldPrices[listing.id] ?? listing.askingPrice);
        void run(listing.id, () => confirmSale(listing.id, memberId, price), "Sale confirmed.");
    }

    if (!memberId) {
        return (
            <div className="empty-note">
                <h2>Who are you?</h2>
                <p>Pick your name in the "You are" note at the top to see the flyers you are selling.</p>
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
                {LANES.map((lane, index) => {
                    const items = listings.filter((l) => l.status === lane.status);
                    return (
                        <div key={lane.status} className="lane" style={{ "--lc": lane.color }}>
                            <h3>
                                <span className="lane-name"><span className="step">{index + 1}</span>{lane.title}</span>
                                <small>{items.length}</small>
                            </h3>
                            <p>{lane.hint}</p>

                            <div className="lane-list">
                                {items.length === 0 && <div className="nothing">Nothing here yet</div>}

                                {items.map((listing) => {
                                    const category = categoryOf(listing.category);
                                    return (
                                        <article key={listing.id}
                                                 className={"mini" + (listing.id === moved ? " arrived" : "")}
                                                 style={{ "--c": category.ink, "--tilt": flyerLook(listing.id).tilt }}>
                                            <h4>{listing.title}</h4>
                                            <div className="row">
                                                <span>{category.label}, {listing.condition}</span>
                                                <b>{formatPrice(listing.askingPrice)}</b>
                                            </div>

                                            <div className="acts">
                                                {(listing.status === "Draft" || listing.status === "Active") && (
                                                    <button className="btn btn-small" type="button" onClick={() => navigate("/flyer/" + listing.id)}>Edit</button>
                                                )}
                                                {listing.status === "Draft" && (
                                                    <button className="btn btn-small btn-ink" type="button"
                                                            onClick={() => run(listing.id, () => publishListing(listing.id, memberId), "Pinned to the board. Everyone can see it now.")}>
                                                        Pin to board
                                                    </button>
                                                )}
                                                {listing.status === "Active" && (
                                                    <button className="btn btn-small" type="button"
                                                            onClick={() => run(listing.id, () => unpublishListing(listing.id, memberId), "Taken down. It is a draft again, only you can see it.")}>
                                                        Take down
                                                    </button>
                                                )}
                                                {(listing.status === "Draft" || listing.status === "Active") && (
                                                    <button className="btn btn-small btn-danger" type="button"
                                                            onClick={() => run(listing.id, () => deleteListing(listing.id), "Deleted.")}>
                                                        Delete
                                                    </button>
                                                )}
                                                {listing.status === "Reserved" && (
                                                    <form className="sale" onSubmit={(e) => submitSale(e, listing)}>
                                                        <label htmlFor={"sold-" + listing.id}>Sold for (lei)
                                                            <input id={"sold-" + listing.id} type="number" min="0" step="0.01"
                                                                   value={soldPrices[listing.id] ?? listing.askingPrice}
                                                                   onChange={(e) => setSoldPrices({ ...soldPrices, [listing.id]: e.target.value })} />
                                                        </label>
                                                        <button className="btn btn-small btn-ink" type="submit">Confirm sale</button>
                                                    </form>
                                                )}
                                            </div>
                                        </article>
                                    );
                                })}
                            </div>
                        </div>
                    );
                })}
            </div>

            <Toast text={toast.text} kind={toast.kind} onDone={() => setToast({ text: "", kind: "" })} />
        </section>
    );
}
