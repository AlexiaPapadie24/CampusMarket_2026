import { useEffect, useState } from "react";
import { Link, useOutletContext } from "react-router-dom";
import { getMyReservations, reserveListing } from "../api.js";
import {
    MAX_ACTIVE_RESERVATIONS, RESERVATION_HOURS, asList, canReserve, errorMessage, errorOf, formatDate
} from "../domainRules.js";

// The "Reserve" note on the details page. The button follows the same rules as the API,
// but the API still has the last word: its errors are shown if a rule fails there.
export default function ReservePanel({ listing, onChanged }) {
    const { memberId } = useOutletContext();
    const [reservations, setReservations] = useState([]);
    const [busy, setBusy] = useState(false);
    const [notice, setNotice] = useState(null);

    useEffect(() => {
        setReservations([]);
        if (!memberId) return;
        let ignore = false;
        getMyReservations(memberId)
            .then((data) => { if (!ignore) setReservations(asList(data)); })
            .catch(() => {});
        return () => { ignore = true; };
    }, [memberId, listing.status]);

    const decision = canReserve({ listing, memberId, reservations, now: new Date() });

    async function reserve() {
        setBusy(true);
        setNotice(null);
        try {
            const created = await reserveListing(listing.id, memberId);
            const when = created && created.expiresAt ? formatDate(created.expiresAt) : "";
            setNotice({
                isError: false,
                text: when ? "Reserved. Your hold expires on " + when + "." : "Reserved for " + RESERVATION_HOURS + " hours."
            });
        } catch (e) {
            setNotice({ isError: true, text: errorOf(e) });
        } finally {
            setBusy(false);
            onChanged();
        }
    }

    return (
        <aside className="reserve-panel">
            <h3>Reserve this flyer</h3>
            <p>A reservation holds the item for {RESERVATION_HOURS} hours. You can hold up to {MAX_ACTIVE_RESERVATIONS} active reservations at once.</p>
            <button className="btn btn-ink" type="button" disabled={!decision.allowed || busy} onClick={reserve}>
                {busy ? "Reserving…" : "Reserve for " + RESERVATION_HOURS + " hours"}
            </button>
            {!decision.allowed && <p className="res-reason">{errorMessage(decision.reason)}</p>}
            {notice && (
                <p className={notice.isError ? "notice-error" : "res-ok"} role={notice.isError ? "alert" : "status"}>
                    {notice.text} {!notice.isError && <Link to="/reservations">View my reservations</Link>}
                </p>
            )}
        </aside>
    );
}
