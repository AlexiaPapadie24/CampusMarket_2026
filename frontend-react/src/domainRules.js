export const RESERVATION_HOURS = 48;
export const MAX_ACTIVE_RESERVATIONS = 3;

const ERROR_MESSAGES = Object.freeze({
    "Member.NotSelected": "Pick your name in the \"You are\" note at the top to reserve.",
    "Listing.NotFound": "This listing does not exist.",
    "Member.NotFound": "This member does not exist.",
    "Reservation.NotFound": "This reservation does not exist.",
    "Listing.NotAvailable": "This listing is not available for reservation (it is not active, or it is reserved by someone else).",
    "Listing.Sold": "This listing has already been sold.",
    "Reservation.OwnListing": "You cannot reserve your own listing.",
    "Reservation.LimitReached": "You already hold " + MAX_ACTIVE_RESERVATIONS + " active reservations. Cancel one to reserve another listing.",
    "Reservation.NotActive": "This reservation is no longer active.",
    "Reservation.NotOwner": "Only the buyer who made the reservation can cancel it.",
    "Listing.ConcurrencyConflict": "Someone else reserved this listing at the same moment. Please refresh and check its status.",
    "Listing.NotReserved": "This listing is not reserved."
});

const HTTP_FALLBACKS = Object.freeze({
    400: "The request is not valid.",
    403: "You are not allowed to do this.",
    404: "Not found.",
    409: "This action conflicts with the current state. Refresh and try again."
});

// The API sends UTC. A value without Z would be read as local time, so we add the Z.
export function toDate(value) {
    if (value === null || value === undefined || value === "") return null;
    let input = value;
    if (typeof input === "string" && /^\d{4}-\d{2}-\d{2}T[\d:.]+$/.test(input.trim())) input = input.trim() + "Z";
    const date = input instanceof Date ? input : new Date(input);
    return Number.isNaN(date.getTime()) ? null : date;
}

const deny = (reason) => ({ allowed: false, reason });
const allow = () => ({ allowed: true, reason: null });

export function asList(data) {
    if (Array.isArray(data)) return data;
    if (data && typeof data === "object") {
        for (const key of ["items", "reservations", "members", "data"]) {
            if (Array.isArray(data[key])) return data[key];
        }
    }
    return [];
}

export function isReservationActive(reservation, now) {
    if (!reservation || reservation.status !== "Active") return false;
    const expiresAt = toDate(reservation.expiresAt);
    return expiresAt !== null && now < expiresAt;
}

export function effectiveStatus(reservation, now) {
    if (reservation.status === "Active" && !isReservationActive(reservation, now)) return "Expired";
    return reservation.status;
}

export function countActiveReservations(reservations, now) {
    return (reservations || []).filter((r) => isReservationActive(r, now)).length;
}

export function timeLeft(expiresAt, now) {
    const end = toDate(expiresAt);
    const remaining = end === null ? 0 : end.getTime() - now.getTime();
    const totalSeconds = Math.floor(Math.max(0, remaining) / 1000);
    return {
        expired: remaining <= 0,
        totalMs: Math.max(0, remaining),
        hours: Math.floor(totalSeconds / 3600),
        minutes: Math.floor((totalSeconds % 3600) / 60),
        seconds: totalSeconds % 60
    };
}

const pad = (n) => String(n).padStart(2, "0");

export function formatTimeLeft(expiresAt, now) {
    const left = timeLeft(expiresAt, now);
    if (left.expired) return "Expired";
    return left.hours + "h " + pad(left.minutes) + "m " + pad(left.seconds) + "s";
}

// Same order as the API: R5 first, then R4, R3, R2.
export function canReserve({ listing, memberId, reservations, now = new Date() }) {
    if (!memberId) return deny("Member.NotSelected");
    if (!listing) return deny("Listing.NotFound");
    if (countActiveReservations(reservations, now) >= MAX_ACTIVE_RESERVATIONS) return deny("Reservation.LimitReached");
    if (listing.status === "Sold") return deny("Listing.Sold");
    if (listing.sellerId === memberId) return deny("Reservation.OwnListing");
    if (listing.status !== "Active") return deny("Listing.NotAvailable");
    return allow();
}

export function canCancel({ reservation, memberId, now = new Date() }) {
    if (!reservation) return deny("Reservation.NotFound");
    if (reservation.buyerId !== memberId) return deny("Reservation.NotOwner");
    if (!isReservationActive(reservation, now)) return deny("Reservation.NotActive");
    return allow();
}

export function errorMessage(code, apiMessage, httpStatus) {
    return ERROR_MESSAGES[code] || apiMessage || HTTP_FALLBACKS[httpStatus] || "Something went wrong. Please try again.";
}

export function errorOf(error) {
    return errorMessage(error && error.code, error && error.apiMessage, error && error.status);
}

export function formatDate(value) {
    const date = toDate(value);
    return date ? date.toLocaleString("ro-RO") : "";
}
