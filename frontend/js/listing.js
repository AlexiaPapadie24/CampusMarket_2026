// T4 — Details page. Calls GET /listings/{id}; the id comes from listing.html?id=...

async function loadListing() {
    const id = getQueryParam("id");
    if (!id) {
        showError("Missing listing id.");
        document.getElementById("loading").hidden = true;
        return;
    }

    try {
        const listing = await apiGet("/listings/" + id);

        document.getElementById("title").textContent = listing.title;
        document.getElementById("category").textContent = listing.category;
        document.getElementById("condition").textContent = listing.condition;
        document.getElementById("asking-price").textContent = formatPrice(listing.askingPrice);
        document.getElementById("original-price").textContent = formatPrice(listing.originalPrice);
        document.getElementById("age").textContent = listing.ageInMonths + " months";
        document.getElementById("status").textContent = listing.status;
        document.getElementById("sold-price").textContent = formatPrice(listing.soldPrice);

        document.getElementById("details").hidden = false;
    } catch (error) {
        showError(error.message); // e.g. 404 "Listing not found"
    } finally {
        document.getElementById("loading").hidden = true;
    }
}

loadMemberPicker().catch((error) => showError(error.message));
void loadListing();
