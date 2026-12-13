// Keep endpoint paths and payloads here. Shared HTTP, CSRF, and error handling lives in api/httpClient.js.
import { request } from "./api/httpClient.js";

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

// ---------- Offers (price negotiation) ----------
// The buyer or seller is the signed-in member: the API reads it from the session cookie.
export const getMyOffers = () => request("GET", "/me/offers");
export const makeOffer = (listingId, amount) => request("POST", "/listings/" + listingId + "/offers", { amount });
export const acceptOffer = (offerId) => request("POST", "/offers/" + offerId + "/accept");
export const rejectOffer = (offerId) => request("POST", "/offers/" + offerId + "/reject");
export const counterOffer = (offerId, amount) => request("POST", "/offers/" + offerId + "/counter", { amount });

// ---------- Messages (Buyer-Seller Chat) ----------
export const getListingMessages = (listingId) =>
    request("GET", "/listings/" + listingId + "/messages");
export const sendListingMessage = (listingId, payload) =>
    request("POST", "/listings/" + listingId + "/messages", payload);
export const getMessageConversations = () =>
    request("GET", "/messages/conversations");
export const markConversationRead = (listingId, otherMemberId) =>
    request("POST", "/messages/conversations/" + listingId + "/" + otherMemberId + "/read");
