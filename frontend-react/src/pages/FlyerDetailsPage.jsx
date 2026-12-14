import { useCallback, useEffect, useState } from "react";
import { Link, useOutletContext, useParams } from "react-router-dom";
import { getListing } from "../api.js";
import { categoryOf, discount, formatPrice } from "../constants.js";
import ReservePanel from "../components/ReservePanel.jsx";
import OfferPanel from "../components/OfferPanel.jsx";

// T4 — Details of one listing, drawn as a big flyer. The id comes from the address: /board/:id
// T7 — With the reserve panel under it. After a reservation the listing is loaded again.
// Offers — a signed-in buyer can also offer a lower price; an accepted offer reserves the flyer.
export default function FlyerDetailsPage() {
    const { id } = useParams();
    const { memberId, members } = useOutletContext();
    const [listing, setListing] = useState(null);
    const [error, setError] = useState("");

    const loadListing = useCallback(() => {
        setError("");
        return getListing(id)
            .then(setListing)
            .catch((e) => setError(e.message));
    }, [id]);

    useEffect(() => {
        void loadListing();
    }, [loadListing]);

    if (error) {
        return (
            <section>
                <Link to="/board" className="back">‹ Back to the board</Link>
                <p className="notice-error" role="alert">{error}</p>
            </section>
        );
    }
    if (!listing) return <p className="loading">Loading the flyer…</p>;

    const category = categoryOf(listing.category);
    const off = discount(listing.askingPrice, listing.originalPrice);
    const seller = (members.find((m) => m.id === listing.sellerId) || {}).name || "the seller";
    const tabText = formatPrice(listing.askingPrice) + " · " + seller;
    const isSeller = memberId && memberId === listing.sellerId;
    const askUrl = `/messages?listingId=${listing.id}&otherMemberId=${listing.sellerId}`;

    return (
        <section>
            <Link to="/board" className="back">‹ Back to the board</Link>
            <article className="details">
                <div className="sheet-flyer" style={{ "--c": category.ink }}>
                    <span className="cat" style={{ alignSelf: "flex-start" }}>{category.label}</span>
                    <h2>{listing.title}</h2>
                    <span className="big-price">{formatPrice(listing.askingPrice)}</span>
                    <div className="tear" aria-hidden="true">
                        {[1, 2, 3, 4, 5, 6, 7, 8].map((n) => <span key={n}>{tabText}</span>)}
                    </div>
                </div>
                <div className="sheet-facts">
                    <span className={"status s-" + listing.status.toLowerCase()}>{listing.status}</span>
                    {listing.soldPrice !== null && <span className="sold-banner">Sold for {formatPrice(listing.soldPrice)}</span>}
                    {off > 0 && <p className="saving">{off}% under the shop price</p>}
                    <dl>
                        <dt>Condition</dt><dd>{listing.condition}</dd>
                        <dt>Price when new</dt><dd>{formatPrice(listing.originalPrice)}</dd>
                        <dt>Age</dt><dd>{listing.ageInMonths} months</dd>
                        <dt>Seller</dt><dd>{seller}</dd>
                    </dl>
                </div>
            </article>
            {listing.status === "Active" && (
                <div className="listing-contact">
                    <Link
                        className="btn btn-ink"
                        to={isSeller ? "/messages" : askUrl}
                    >
                        {isSeller ? "View messages" : "Ask seller"}
                    </Link>
                </div>
            )}
            <ReservePanel listing={listing} onChanged={loadListing} />
            {memberId && !isSeller && listing.status !== "Draft" && listing.status !== "Sold" && (
                <OfferPanel listing={listing} memberId={memberId} onChanged={loadListing} />
            )}
        </section>
    );
}
