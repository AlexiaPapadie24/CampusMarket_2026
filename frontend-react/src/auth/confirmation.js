const EMAIL_DELIVERY_ERROR = "The email could not be sent. Check the Brevo settings and try again.";
const CONFIRMATION_HINT = "Confirm your email to activate your account.";

export function getConfirmationRouteState(search, state = {}) {
    state ??= {};
    const query = new URLSearchParams(search);
    const email = state.email || query.get("email") || "";
    const token = state.token || query.get("token") || "";
    const returnTo = state.from?.pathname || state.returnTo || query.get("returnTo") || "";
    const error = state.error || (state.message === EMAIL_DELIVERY_ERROR ? state.message : "");
    const message = error
        ? ""
        : state.message || (query.has("token") ? CONFIRMATION_HINT : "");

    return { email, token, returnTo, message, error };
}

export function getSafeReturnTo(returnTo) {
    if (returnTo === "/flyer") return returnTo;

    const prefix = "/flyer/";
    return returnTo.startsWith(prefix) && /^[0-9a-f-]{36}$/i.test(returnTo.slice(prefix.length))
        ? returnTo
        : "/stall";
}
