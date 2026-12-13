import { useCallback, useEffect, useState } from "react";
import { acceptOffer, getMyOffers, makeOffer, rejectOffer } from "../api.js";
import { formatPrice } from "../constants.js";

const REFRESH_MS = 5000;

// Buyer side of the price negotiation, under the flyer details.
// Shows the buyer's latest offer for this listing and the buttons that make sense for it.
export default function OfferPanel({ listing, memberId, onChanged }) {
    const [offer, setOffer] = useState(null);
    const [amount, setAmount] = useState("");
    const [error, setError] = useState("");
    const [busy, setBusy] = useState(false);

    const load = useCallback(async () => {
        try {
            const offers = await getMyOffers();
            setOffer(offers.find((o) => o.listingId === listing.id && o.buyerId === memberId) || null);
        } catch (e) {
            setError(e.message);
        }
    }, [listing.id, memberId]);

    // The seller can answer at any moment, so the panel asks again every few seconds.
    useEffect(() => {
        void load();
        const timer = setInterval(() => void load(), REFRESH_MS);
        return () => clearInterval(timer);
    }, [load]);

    async function act(action) {
        setBusy(true);
        setError("");
        try {
            await action();
            await load();
            await onChanged();
        } catch (e) {
            setError(e.message);
        } finally {
            setBusy(false);
        }
    }

    function submit(e) {
        e.preventDefault();
        void act(async () => {
            await makeOffer(listing.id, Number(amount));
            setAmount("");
        });
    }

    const status = offer?.status;
    const canOffer = listing.status === "Active" && (!offer || status === "Rejected");

    return (
        <section className="offer-panel" aria-label="Make an offer">
            <h3>Make an offer</h3>
            {error && <p className="notice-error" role="alert">{error}</p>}

            {status === "Pending" && (
                <p>Your offer of <b>{formatPrice(offer.amount)}</b> is waiting for the seller.
                    <button className="btn btn-small" type="button" disabled={busy}
                            onClick={() => act(() => rejectOffer(offer.id))}>Withdraw</button>
                </p>
            )}

            {status === "Countered" && (
                <div>
                    <p>You offered {formatPrice(offer.amount)}. The seller asks <b>{formatPrice(offer.counterAmount)}</b>.</p>
                    <div className="offer-actions">
                        <button className="btn btn-small btn-ink" type="button" disabled={busy}
                                onClick={() => act(() => acceptOffer(offer.id))}>Accept {formatPrice(offer.counterAmount)}</button>
                        <button className="btn btn-small" type="button" disabled={busy}
                                onClick={() => act(() => rejectOffer(offer.id))}>Decline</button>
                    </div>
                </div>
            )}

            {status === "Accepted" && (
                <p className="offer-deal">Deal! It is reserved for you at <b>{formatPrice(offer.agreedPrice)}</b>.</p>
            )}

            {canOffer && (
                <form className="offer-form" onSubmit={submit}>
                    {status === "Rejected" && <p>Your last offer was closed. You can make a new one.</p>}
                    <label htmlFor="offer-amount">Your price (lei)
                        <input id="offer-amount" type="number" min="0" step="0.01" required
                               placeholder={"under " + listing.askingPrice}
                               value={amount} onChange={(e) => setAmount(e.target.value)} />
                    </label>
                    <button className="btn btn-ink" type="submit" disabled={busy || !amount}>Send offer</button>
                </form>
            )}
        </section>
    );
}
