import { useCallback, useEffect, useState } from "react";
import { Link, useOutletContext } from "react-router-dom";
import { cancelReservation, getListing, getMyReservations } from "../api.js";
import { flyerLook } from "../constants.js";
import {
    MAX_ACTIVE_RESERVATIONS, asList, canCancel, countActiveReservations, effectiveStatus,
    errorOf, formatDate, formatTimeLeft, isReservationActive
} from "../domainRules.js";
import Toast from "../components/Toast.jsx";

// T7 — My reservations: the current member's reservations, the 48h countdown and cancel.
export default function MyReservationsPage() {
    const { memberId } = useOutletContext();
    const [reservations, setReservations] = useState([]);
    const [titles, setTitles] = useState({});
    const [loaded, setLoaded] = useState(false);
    const [busyId, setBusyId] = useState(null);
    const [now, setNow] = useState(new Date());
    const [toast, setToast] = useState({ text: "", kind: "" });

    useEffect(() => {
        const timer = setInterval(() => setNow(new Date()), 1000);
        return () => clearInterval(timer);
    }, []);

    const load = useCallback(async () => {
        if (!memberId) return;
        try {
            const list = asList(await getMyReservations());
            const ids = [...new Set(list.map((r) => r.listingId))];
            const entries = await Promise.all(ids.map(async (id) => {
                try { return [id, (await getListing(id)).title]; }
                catch { return [id, "Listing " + String(id).slice(0, 8)]; }
            }));
            setTitles(Object.fromEntries(entries));
            setReservations(list);
        } catch (e) {
            setReservations([]);
            setToast({ text: errorOf(e), kind: "error" });
        } finally {
            setLoaded(true);
        }
    }, [memberId]);

    useEffect(() => {
        setReservations([]);
        setLoaded(false);
        void load();
    }, [load, memberId]);

    async function onCancel(reservation) {
        if (!window.confirm("Cancel this reservation? The listing becomes available to other buyers.")) return;
        setBusyId(reservation.id);
        try {
            await cancelReservation(reservation.id);
            setToast({ text: "Reservation cancelled.", kind: "" });
        } catch (e) {
            setToast({ text: errorOf(e), kind: "error" });
        }
        await load();
        setBusyId(null);
    }

    if (!memberId) {
        return (
            <div className="empty-note">
                <h2>Who are you?</h2>
                <p>Pick your name in the "You are" note at the top to see your reservations.</p>
            </div>
        );
    }

    const sorted = [...reservations].sort((a, b) => {
        const byActive = Number(isReservationActive(b, now)) - Number(isReservationActive(a, now));
        return byActive !== 0 ? byActive : new Date(b.createdAt) - new Date(a.createdAt);
    });
    const active = countActiveReservations(reservations, now);

    return (
        <section>
            <div className="stall-head">
                <div>
                    <h2>My reservations</h2>
                    <p>Active reservations: {active} of {MAX_ACTIVE_RESERVATIONS}. A hold lasts 48 hours.</p>
                </div>
                <Link to="/board" className="btn btn-ink">Browse the board</Link>
            </div>

            {!loaded && <p className="loading">Looking for your reservations…</p>}
            {loaded && sorted.length === 0 && (
                <div className="empty-note">
                    <h2>No reservations yet</h2>
                    <p>Open a flyer on the board and reserve it.</p>
                </div>
            )}

            <div className="res-list">
                {sorted.map((r) => {
                    const status = effectiveStatus(r, now);
                    const decision = canCancel({ reservation: r, memberId, now });
                    return (
                        <article key={r.id} className={"res-card res-" + status.toLowerCase()} style={{ "--tilt": flyerLook(r.id).tilt }}>
                            <span className={"res-badge res-badge-" + status.toLowerCase()}>{status}</span>
                            <h3><Link to={"/board/" + r.listingId}>{titles[r.listingId] || "Listing"}</Link></h3>
                            <p>Reserved on {formatDate(r.createdAt)}</p>
                            <p>Expires on {formatDate(r.expiresAt)}</p>
                            {status === "Active" && <p className="res-countdown">Time left: {formatTimeLeft(r.expiresAt, now)}</p>}
                            {decision.allowed && (
                                <button className="btn btn-small btn-danger" type="button" disabled={busyId === r.id} onClick={() => onCancel(r)}>
                                    {busyId === r.id ? "Cancelling…" : "Cancel reservation"}
                                </button>
                            )}
                        </article>
                    );
                })}
            </div>
            <Toast text={toast.text} kind={toast.kind} onDone={() => setToast({ text: "", kind: "" })} />
        </section>
    );
}
