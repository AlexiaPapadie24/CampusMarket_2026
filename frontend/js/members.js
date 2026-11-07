// T3 — Member registration and list. Domain validation stays in the API.

const memberForm = document.getElementById("member-form");
const registerButton = document.getElementById("register");
let currentMembers = [];

async function loadMembers() {
    showError("");
    document.getElementById("loading").hidden = false;
    document.getElementById("empty").hidden = true;
    document.getElementById("member-list").hidden = true;

    try {
        const members = await apiGet("/members");
        populateMemberPicker(members);
        renderMembers(members);
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        document.getElementById("loading").hidden = true;
    }
}

function renderMembers(members) {
    currentMembers = members;
    const list = document.getElementById("member-list");
    list.replaceChildren();

    for (const member of members) {
        list.appendChild(createMemberListItem(member));
    }

    document.getElementById("empty").hidden = members.length > 0;
    list.hidden = members.length === 0;
}

function createMemberListItem(member) {
    const item = document.createElement("li");
    item.className = "member-card";

    const details = document.createElement("div");
    details.className = "member-details";

    const name = document.createElement("a");
    name.className = "member-name";
    name.href = "member.html?id=" + encodeURIComponent(member.id);
    name.textContent = member.name;

    const email = document.createElement("p");
    email.className = "member-email";
    email.textContent = member.email;

    const selected = document.createElement("span");
    selected.className = "member-current-badge";
    selected.textContent = "Current member";
    selected.hidden = member.id !== getCurrentMemberId();

    details.append(name, email, selected);

    const actions = document.createElement("div");
    actions.className = "member-actions";

    const selectButton = document.createElement("button");
    selectButton.type = "button";
    selectButton.textContent = selected.hidden ? "Use this member" : "Currently selected";
    selectButton.disabled = !selected.hidden;
    selectButton.addEventListener("click", () => {
        selectCurrentMember(member.id);
        showMessage(member.name + " is now the current member.");
        renderMembers(currentMembers);
    });

    const profileLink = document.createElement("a");
    profileLink.className = "button-link";
    profileLink.href = name.href;
    profileLink.textContent = "View profile";

    actions.append(selectButton, profileLink);
    item.append(details, actions);
    return item;
}

memberForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    showError("");
    showMessage("");

    registerButton.disabled = true;
    registerButton.textContent = "Registering...";

    try {
        const member = await apiPost("/members", {
            name: document.getElementById("name").value.trim(),
            email: document.getElementById("email").value.trim()
        });

        memberForm.reset();
        selectCurrentMember(member.id);
        showMessage("Member registered successfully.");
        await loadMembers();
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        registerButton.disabled = false;
        registerButton.textContent = "Register";
    }
});

if (getQueryParam("deleted") === "true") {
    showMessage("Member deleted successfully.");
    window.history.replaceState({}, "", "members.html");
}

void loadMembers();
