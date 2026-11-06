// One place for every HTTP call to the API and its { code, message } error contract.

const API_URL = "http://localhost:5080/api/v1";

const HTTP_ERROR_MESSAGES = {
    400: "Some of the information is invalid.",
    403: "You do not have permission to perform this action.",
    404: "The requested item could not be found.",
    409: "This action conflicts with the current data."
};

const API_ERROR_MESSAGES = {
    "Member.EmailExists": "This email is already in use. Choose another email address.",
    "Listing.NotOwner": "Only the listing's seller can perform this action."
};

class ApiError extends Error {
    constructor(status, code, serverMessage, userMessage) {
        super(userMessage);
        this.name = "ApiError";
        this.status = status;
        this.code = code;
        this.serverMessage = serverMessage;
    }
}

function getApiErrorMessage(status, code, serverMessage) {
    if (code && Object.hasOwn(API_ERROR_MESSAGES, code)) {
        return API_ERROR_MESSAGES[code];
    }

    const prefix = HTTP_ERROR_MESSAGES[status];
    if (!prefix) {
        return serverMessage || "The request could not be completed. Please try again.";
    }

    return serverMessage ? prefix + " " + serverMessage : prefix;
}

async function readResponseBody(response) {
    const body = await response.text();
    if (!body) return null;

    try {
        return JSON.parse(body);
    } catch {
        return { message: body };
    }
}

function getErrorDetails(data) {
    if (!data || typeof data !== "object") {
        return { code: null, message: typeof data === "string" ? data : "" };
    }

    const validationMessages = data.errors && typeof data.errors === "object"
        ? Object.values(data.errors).flat().filter((value) => typeof value === "string").join(" ")
        : "";

    return {
        code: typeof data.code === "string" ? data.code : null,
        message: [data.message, data.detail, validationMessages, data.title]
            .find((value) => typeof value === "string" && value.trim().length > 0) || ""
    };
}

async function apiRequest(method, path, body) {
    const options = { method: method, headers: {} };

    if (body !== undefined) {
        options.headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    let response;
    try {
        response = await fetch(API_URL + path, options);
    } catch {
        throw new ApiError(
            0,
            null,
            "",
            "The API could not be reached. Check that it is running at http://localhost:5080."
        );
    }

    if (response.status === 204) {
        return null;
    }

    const data = await readResponseBody(response);

    if (!response.ok) {
        const details = getErrorDetails(data);
        throw new ApiError(
            response.status,
            details.code,
            details.message,
            getApiErrorMessage(response.status, details.code, details.message)
        );
    }

    return data;
}

function apiGet(path) { return apiRequest("GET", path); }
function apiPost(path, body) { return apiRequest("POST", path, body); }
function apiPut(path, body) { return apiRequest("PUT", path, body); }
function apiDelete(path) { return apiRequest("DELETE", path); }

// ---------- Current member (no authentication: the selected member id is saved in the browser) ----------

const CURRENT_MEMBER_KEY = "currentMemberId";

function getCurrentMemberId() {
    return localStorage.getItem(CURRENT_MEMBER_KEY);
}

function setCurrentMemberId(id) {
    if (id) {
        localStorage.setItem(CURRENT_MEMBER_KEY, id);
    } else {
        localStorage.removeItem(CURRENT_MEMBER_KEY);
    }
}

// Fills <select id="member-picker"> with GET /members and remembers the choice.
async function loadMemberPicker(onChange) {
    const picker = document.getElementById("member-picker");
    if (!picker) return;

    const members = await apiGet("/members");
    populateMemberPicker(members, onChange);
}

// Reuse this when a page already has a fresh member list, avoiding another GET /members call.
function populateMemberPicker(members, onChange) {
    const picker = document.getElementById("member-picker");
    if (!picker) return;

    if (!Array.isArray(members)) {
        throw new Error("The members response has an unexpected format.");
    }

    const placeholder = document.createElement("option");
    placeholder.value = "";
    placeholder.textContent = members.length === 0 ? "No members available" : "-- choose member --";
    picker.replaceChildren(placeholder);

    for (const member of members) {
        const option = document.createElement("option");
        option.value = member.id;
        option.textContent = member.name;
        picker.appendChild(option);
    }

    const savedMemberId = getCurrentMemberId();
    const savedMemberExists = members.some((member) => member.id === savedMemberId);
    if (savedMemberId && !savedMemberExists) {
        setCurrentMemberId(null);
    }

    picker.value = savedMemberExists ? savedMemberId : "";
    picker.disabled = members.length === 0;

    picker.onchange = () => {
        setCurrentMemberId(picker.value);
        if (onChange) void onChange();
    };
}

function selectCurrentMember(id) {
    setCurrentMemberId(id);

    const picker = document.getElementById("member-picker");
    if (picker) picker.value = id || "";
}

// ---------- Small helpers used by every page ----------

function showError(message) {
    const box = document.getElementById("error");
    if (!box) return;

    box.textContent = message;
    box.hidden = !message;
}

function getErrorMessage(error) {
    return error && typeof error.message === "string" && error.message
        ? error.message
        : "Something went wrong. Please try again.";
}

function showMessage(message) {
    const box = document.getElementById("message");
    box.textContent = message;
    box.hidden = !message;
}

function formatPrice(value) {
    return value === null || value === undefined ? "-" : value + " RON";
}

function getQueryParam(name) {
    return new URLSearchParams(window.location.search).get(name);
}
