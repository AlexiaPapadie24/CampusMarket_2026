import { Link } from "react-router-dom";
import { categoryOf, discount, flyerLook, formatPrice } from "../constants.js";

// One listing drawn as a pinned flyer: category stamp, title, price, discount stamp
// and the tear-off tabs at the bottom (price + seller name, like a real campus flyer).
// With "to" it is a link (on the board); without it, it is only a picture (the live preview).
export default function Flyer({ listing, sellerName, to, index = 0 }) {
    const category = categoryOf(listing.category);
    const look = flyerLook(listing.id || "preview");
    const off = discount(listing.askingPrice, listing.originalPrice);
    const tabText = formatPrice(listing.askingPrice) + " · " + (sellerName || "you");

    const content = (
        <>
            {look.tape ? <span className="tape" aria-hidden="true" /> : <span className="pin" aria-hidden="true" />}
            {off > 0 && (
                <span className="offstamp" aria-label={off + "% under the price when new"}>
                    −{off}%<small>vs new</small>
                </span>
            )}
            <span className="cat">{category.label}</span>
            <h3>{listing.title || "Your title here"}</h3>
            <p className="meta">
                {listing.condition} condition
                {listing.ageInMonths !== "" && listing.ageInMonths !== undefined && ", " + listing.ageInMonths + " months old"}
            </p>
            <span className="big-price">{formatPrice(listing.askingPrice)}</span>
            <div className="tear" aria-hidden="true">
                {[1, 2, 3, 4, 5, 6].map((n) => <span key={n}>{tabText}</span>)}
            </div>
        </>
    );

    const className = "flyer " + look.paper;
    const style = { "--c": category.ink, "--tilt": look.tilt, "--i": index };

    return to
        ? <Link to={to} className={className} style={style}>{content}</Link>
        : <div className={className} style={style}>{content}</div>;
}
