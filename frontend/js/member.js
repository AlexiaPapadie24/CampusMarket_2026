// T3 — Member profile. Member invariants and email uniqueness are enforced by the API.

const memberId = getQueryParam("id");
const profile = document.getElementById("profile");
const memberForm = document.getElementById("member-form");
const saveButton = document.getElementById("save");
const deleteButton = document.getElementById("delete");

async function loadMember() {
    showError("");

    if (!memberId) {
        showError("Choose a member from the member list first.");
        document.getElementById("loading").hidden = true;
        return;
    }

    try {
        const member = await apiGet("/members/" + encodeURIComponent(memberId));
        renderMember(member);
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        document.getElementById("loading").hidden = true;
    }
}

function renderMember(member) {
    document.getElementById("profile-title").textContent = member.name + "'s profile";
    document.getElementById("name").value = member.name;
    document.getElementById("email").value = member.email;
    profile.hidden = false;
}

memberForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    showError("");
    showMessage("");
    saveButton.disabled = true;
    saveButton.textContent = "Saving...";

    try {
        const member = await apiPut("/members/" + encodeURIComponent(memberId), {
            name: document.getElementById("name").value.trim(),
            email: document.getElementById("email").value.trim()
        });

        renderMember(member);
        showMessage("Member profile updated successfully.");
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        saveButton.disabled = false;
        saveButton.textContent = "Save changes";
    }
});

deleteButton.addEventListener("click", async () => {
    const confirmed = window.confirm("Delete this member? This action cannot be undone.");
    if (!confirmed) return;

    showError("");
    showMessage("");
    deleteButton.disabled = true;
    deleteButton.textContent = "Deleting...";

    try {
        await apiDelete("/members/" + encodeURIComponent(memberId));
        if (getCurrentMemberId() === memberId) {
            setCurrentMemberId(null);
        }
        window.location.href = "members.html?deleted=true";
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        deleteButton.disabled = false;
        deleteButton.textContent = "Delete member";
    }
});

loadMemberPicker().catch((error) => showError(getErrorMessage(error)));
void loadMember();
