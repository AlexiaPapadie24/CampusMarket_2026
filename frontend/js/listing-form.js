// T5 — Draft creation form and edit form (same page).
// listing-form.html          -> POST /listings      (create draft)
// listing-form.html?id=...   -> PUT  /listings/{id} (edit)

const listingId = getQueryParam("id");

function readForm() {
    return {
        title: document.getElementById("title").value,
        category: document.getElementById("category").value,
        condition: document.getElementById("condition").value,
        originalPrice: Number(document.getElementById("original-price").value),
        askingPrice: Number(document.getElementById("asking-price").value),
        ageInMonths: Number(document.getElementById("age").value)
    };
}

async function loadForEdit() {
    document.getElementById("form-title").textContent = "Edit listing";
    document.getElementById("save").textContent = "Save changes";

    try {
        const listing = await apiGet("/listings/" + listingId);
        document.getElementById("title").value = listing.title;
        document.getElementById("category").value = listing.category;
        document.getElementById("condition").value = listing.condition;
        document.getElementById("original-price").value = listing.originalPrice;
        document.getElementById("asking-price").value = listing.askingPrice;
        document.getElementById("age").value = listing.ageInMonths;
    } catch (error) {
        showError(error.message);
    }
}

document.getElementById("listing-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    showError("");

    try {
        if (listingId) {
            await apiPut("/listings/" + listingId, readForm());
        } else {
            const sellerId = getCurrentMemberId();
            if (!sellerId) {
                showError("Choose the current member first.");
                return;
            }
            const body = readForm();
            body.sellerId = sellerId;
            await apiPost("/listings", body);
        }
        window.location.href = "my-listings.html";
    } catch (error) {
        showError(error.message); // e.g. 400 "Asking price must be greater than zero."
    }
});

loadMemberPicker().catch((error) => showError(error.message));
if (listingId) {
    void loadForEdit();
}
