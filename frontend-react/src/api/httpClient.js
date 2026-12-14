const API_URL = "http://localhost:5080/api/v1";
const READ_METHODS = new Set(["GET", "HEAD", "OPTIONS"]);
const PUBLIC_WRITE_PATHS = new Set(["/listings/price-suggestion"]);

const HTTP_ERROR_MESSAGES = {
    400: "Some of the information is invalid.",
    401: "Please sign in and try again.",
    403: "You do not have permission to perform this action.",
    404: "The requested item could not be found.",
    409: "This action conflicts with the current data.",
    429: "Too many attempts. Please wait a moment and try again.",
    503: "This service is temporarily unavailable."
};

const API_UNREACHABLE_MESSAGE =
    "The API could not be reached. Check that it is running at http://localhost:5080.";

export async function request(method, path, body) {
    const options = createRequestOptions(method);
    if (requiresCsrf(method, path)) {
        options.headers["X-CSRF-TOKEN"] = await getCsrfToken();
    }
    if (body !== undefined) {
        options.headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    const response = await send(API_URL + path, options);
    if (response.status === 204) return null;

    const data = await response.json().catch(() => null);
    if (!response.ok) throw createApiError(response.status, data);
    return data;
}

function createRequestOptions(method) {
    return { method, headers: {}, credentials: "include" };
}

function requiresCsrf(method, path) {
    return !READ_METHODS.has(method.toUpperCase()) && !PUBLIC_WRITE_PATHS.has(path);
}

async function send(url, options) {
    try {
        return await fetch(url, options);
    } catch {
        throw createError(API_UNREACHABLE_MESSAGE, 0, "Network.Unreachable");
    }
}

async function getCsrfToken() {
    const response = await send(API_URL + "/auth/csrf", {
        method: "GET",
        credentials: "include",
        cache: "no-store"
    });
    if (!response.ok) {
        throw createError(
            "Could not establish a secure request. Refresh the page and try again.",
            response.status,
            "Security.CsrfUnavailable"
        );
    }

    const csrf = await response.json();
    return csrf.requestToken;
}

function createApiError(status, data) {
    const prefix = HTTP_ERROR_MESSAGES[status] || "The request failed.";
    const apiMessage = data?.message || null;
    const message = apiMessage ? `${prefix} ${apiMessage}` : prefix;
    return createError(message, status, data?.code, apiMessage);
}

function createError(message, status, code, apiMessage) {
    const error = new Error(message);
    error.status = status;
    error.code = code || null;
    error.apiMessage = apiMessage || null;
    return error;
}
