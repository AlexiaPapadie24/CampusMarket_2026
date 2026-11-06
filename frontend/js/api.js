// One place for every HTTP call to the API.
// The API returns errors as { code, message }, so we turn them into a JavaScript Error with that message.
// Note: "void loadSomething()" in the page scripts means "start it, don't wait for it";
// every load function catches its own errors and shows them on the page.

const API_URL = "http://localhost:5080/api/v1";

async function apiRequest(method, path, body) {
    const options = { method: method, headers: {} };

    if (body !== undefined) {
        options.headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    const response = await fetch(API_URL + path, options);

    if (response.status === 204) {
        return null;
    }

    const data = await response.json().catch(() => null);

    if (!response.ok) {
        const message = data && data.message ? data.message : "Request failed (" + response.status + ").";
        throw new Error(message);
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
    localStorage.setItem(CURRENT_MEMBER_KEY, id);
}

// Fills <select id="member-picker"> with GET /members and remembers the choice.
async function loadMemberPicker(onChange) {
    const picker = document.getElementById("member-picker");
    const members = await apiGet("/members");

    picker.innerHTML = '<option value="">-- choose member --</option>';
    for (const member of members) {
        const option = document.createElement("option");
        option.value = member.id;
        option.textContent = member.name;
        picker.appendChild(option);
    }

    picker.value = getCurrentMemberId() || "";

    picker.addEventListener("change", () => {
        setCurrentMemberId(picker.value);
        if (onChange) void onChange();
    });
}

// ---------- Small helpers used by every page ----------

function showError(message) {
    const box = document.getElementById("error");
    box.textContent = message;
    box.hidden = !message;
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
