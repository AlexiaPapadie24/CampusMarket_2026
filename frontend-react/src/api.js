// One place for every HTTP call to the API.
// The API returns errors as { code, message }; we turn them into an Error with a readable message.
// The Error also carries status, code and apiMessage so the screens can show friendly texts.
const API_URL = "http://localhost:5080/api/v1";
const API_UNREACHABLE_MESSAGE = "The API could not be reached. Check that it is running at http://localhost:5080.";

const HTTP_ERROR_MESSAGES = {
    400: "Some of the information is invalid.",
    401: "Please sign in and try again.",
    403: "You do not have permission to perform this action.",
    404: "The requested item could not be found.",
    409: "This action conflicts with the current data.",
    429: "Too many attempts. Please wait a moment and try again.",
    503: "This service is temporarily unavailable."
};

function fail(message, status, code, apiMessage) {
    const error = new Error(message);
    error.status = status;
    error.code = code || null;
    error.apiMessage = apiMessage || null;
    return error;
}

const READ_METHODS = ["GET", "HEAD", "OPTIONS"];

// Every call sends the session cookie (credentials: "include"), so the API knows who is signed in.
// Every call that changes data also sends an anti-forgery (CSRF) token in the X-CSRF-TOKEN header.
async function request(method, path, body) {
    const options = { method, headers: {}, credentials: "include" };
    // Price suggestion is a public calculation, not a state-changing write, so it needs no token.
    const needsCsrf = !READ_METHODS.includes(method.toUpperCase()) && path !== "/listings/price-suggestion";
    if (needsCsrf) {
        options.headers["X-CSRF-TOKEN"] = await getCsrfToken();
    }
    if (body !== undefined) {
        options.headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    const response = await send(API_URL + path, options);
    if (response.status === 204) return null;
    const data = await response.json().catch(() => null);
    if (!response.ok) throw errorFrom(response.status, data);
    return data;
}

// fetch, but a network failure becomes a readable error.
async function send(url, options) {
    try {
        return await fetch(url, options);
    } catch {
        throw fail(API_UNREACHABLE_MESSAGE, 0, "Network.Unreachable");
    }
}

async function getCsrfToken() {
    const response = await send(API_URL + "/auth/csrf", { method: "GET", credentials: "include", cache: "no-store" });
    if (!response.ok) {
        throw fail("Could not establish a secure request. Refresh the page and try again.", response.status, "Security.CsrfUnavailable");
    }
    const csrf = await response.json();
    return csrf.requestToken;
}

// Turns the API answer { code, message } into an Error with a friendly text.
function errorFrom(status, data) {
    const prefix = HTTP_ERROR_MESSAGES[status] || "The request failed.";
    const apiMessage = data?.message || null;
    return fail(apiMessage ? prefix + " " + apiMessage : prefix, status, data?.code, apiMessage);
}

// ---------- Members ----------
export const getMembers = () => request("GET", "/members");
export const getCurrentMember = () => request("GET", "/auth/me");
export const register = (data) => request("POST", "/auth/register", data);
export const login = (data) => request("POST", "/auth/login", data);
export const logout = () => request("POST", "/auth/logout");
export const confirmEmail = (data) => request("POST", "/auth/confirm-email", data);
export const resendConfirmation = (data) => request("POST", "/auth/resend-confirmation", data);
export const requestPasswordReset = (data) => request("POST", "/auth/forgot-password", data);
export const resetPassword = (data) => request("POST", "/auth/reset-password", data);

// ---------- Listings (T4 + T5) ----------
export function getListings({ category, minPrice, maxPrice, search, sort, page, pageSize, sellerId }) {
    const params = new URLSearchParams();
    if (category) params.set("category", category);
    if (minPrice) params.set("minPrice", minPrice);
    if (maxPrice) params.set("maxPrice", maxPrice);
    if (search && search.trim()) params.set("search", search.trim());
    if (sort) params.set("sort", sort);
    if (sellerId) params.set("sellerId", sellerId);
    params.set("page", page || 1);
    params.set("pageSize", pageSize || 8);
    return request("GET", "/listings?" + params.toString());
}

export const getListing = (id) => request("GET", "/listings/" + id);
export const suggestPrice = (data) => request("POST", "/listings/price-suggestion", data);
export const createListing = (listing) => request("POST", "/listings", listing);
export const updateListing = (id, listing) => request("PUT", "/listings/" + id, listing);
export const deleteListing = (id) => request("DELETE", "/listings/" + id);
// The seller is the signed-in member: the API reads it from the session cookie, not from the body.
export const publishListing = (id) => request("POST", "/listings/" + id + "/publish");
export const unpublishListing = (id) => request("POST", "/listings/" + id + "/unpublish");
export const confirmSale = (id, soldPrice) => request("POST", "/listings/" + id + "/confirm-sale", { soldPrice });

// ---------- Reservations (T7) ----------
export const getMyReservations = () => request("GET", "/me/reservations");
export const reserveListing = (listingId) =>
    request("POST", "/listings/" + listingId + "/reservations");
export const cancelReservation = (reservationId) =>
    request("POST", "/reservations/" + reservationId + "/cancel");

// ---------- Messages (Buyer-Seller Chat) ----------
export const getListingMessages = (listingId) =>
    request("GET", "/listings/" + listingId + "/messages");
export const sendListingMessage = (listingId, payload) =>
    request("POST", "/listings/" + listingId + "/messages", payload);
export const getMessageConversations = () =>
    request("GET", "/messages/conversations");
export const markConversationRead = (listingId, otherMemberId) =>
    request("POST", "/messages/conversations/" + listingId + "/" + otherMemberId + "/read");
