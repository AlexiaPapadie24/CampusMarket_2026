import { useState } from "react";
import { acceptOffer, counterOffer, rejectOffer } from "../api.js";
import { formatPrice } from "../constants.js";

// Seller side of the price negotiation: the open offers for one listing in My stall.
// run(...) is the stall's helper: it runs the action, shows the message and reloads.
export default function StallOffers({ listing, offers, buyerName, run }) {
    const open = offers.filter((o) => o.status === "Pending" || o.status === "Countered");
    if (open.length === 0) return null;

    return (
        <ul className="stall-offers" aria-label="Offers">
            {open.map((offer) => (
                <li key={offer.id}>
                    {offer.status === "Pending"
                        ? <PendingOffer listing={listing} offer={offer} buyer={buyerName(offer.buyerId)} run={run} />
                        : <span><b>{buyerName(offer.buyerId)}</b> offered {formatPrice(offer.amount)}. You asked {formatPrice(offer.counterAmount)}, waiting for the buyer.</span>}
                </li>
            ))}
        </ul>
    );
}

function PendingOffer({ listing, offer, buyer, run }) {
    const [counter, setCounter] = useState("");

    function submitCounter(e) {
        e.preventDefault();
        void run(listing.id, () => counterOffer(offer.id, Number(counter)), "Counter-offer sent.");
    }

    return (
        <div>
            <span><b>{buyer}</b> offers <b className="offer-amount">{formatPrice(offer.amount)}</b></span>
            <div className="offer-actions">
                <button className="btn btn-small btn-ink" type="button"
                        onClick={() => run(listing.id, () => acceptOffer(offer.id), "Offer accepted. The flyer is reserved for the buyer.")}>
                    Accept
                </button>
                <button className="btn btn-small" type="button"
                        onClick={() => run(listing.id, () => rejectOffer(offer.id), "Offer declined.")}>
                    Decline
                </button>
            </div>
            <form className="offer-counter" onSubmit={submitCounter}>
                <label htmlFor={"counter-" + offer.id}>Counter (lei)
                    <input id={"counter-" + offer.id} type="number" min="0" step="0.01" required
                           value={counter} onChange={(e) => setCounter(e.target.value)} />
                </label>
                <button className="btn btn-small" type="submit" disabled={!counter}>Send</button>
            </form>
        </div>
    );
}
