// T5 — Seller screen: the current member's listings with the actions allowed for each status.
//   Draft    -> Edit, Publish, Delete
//   Active   -> Edit, Delete
//   Reserved -> Confirm sale (with SoldPrice)
//   Sold     -> nothing
// The API enforces the rules anyway; the buttons only show what makes sense.

async function loadMyListings() {
    showError("");
    document.getElementById("table").hidden = true;
    document.getElementById("empty").hidden = true;

    const sellerId = getCurrentMemberId();
    if (!sellerId) {
        showError("Choose the current member first.");
        return;
    }

    document.getElementById("loading").hidden = false;
    try {
        const data = await apiGet("/listings?sellerId=" + sellerId + "&pageSize=100");
        renderMyListings(data.items);
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        document.getElementById("loading").hidden = true;
    }
}

function renderMyListings(items) {
    const rows = document.getElementById("rows");
    rows.innerHTML = "";

    for (const listing of items) {
        const row = document.createElement("tr");
        row.innerHTML =
            '<td><a href="listing.html?id=' + listing.id + '"></a></td>' +
            "<td>" + listing.status + "</td>" +
            "<td>" + formatPrice(listing.askingPrice) + "</td>" +
            '<td class="actions"></td>';
        row.querySelector("a").textContent = listing.title;

        const actions = row.querySelector(".actions");

        if (listing.status === "Draft" || listing.status === "Active") {
            addButton(actions, "Edit", () => window.location.href = "listing-form.html?id=" + listing.id);
        }
        if (listing.status === "Draft") {
            addButton(actions, "Publish", () => void publish(listing.id));
        }
        if (listing.status === "Draft" || listing.status === "Active") {
            addButton(actions, "Delete", () => void remove(listing.id));
        }
        if (listing.status === "Reserved") {
            const priceInput = document.createElement("input");
            priceInput.type = "number";
            priceInput.min = "0";
            priceInput.step = "0.01";
            priceInput.placeholder = "Sold price";
            priceInput.value = listing.askingPrice;
            actions.appendChild(priceInput);
            addButton(actions, "Confirm sale", () => void confirmSale(listing.id, priceInput.value));
        }

        rows.appendChild(row);
    }

    document.getElementById("empty").hidden = items.length > 0;
    document.getElementById("table").hidden = items.length === 0;
}

function addButton(parent, text, onClick) {
    const button = document.createElement("button");
    button.textContent = text;
    button.addEventListener("click", onClick);
    parent.appendChild(button);
}

async function publish(id) {
    await runAction(() => apiPost("/listings/" + id + "/publish", { sellerId: getCurrentMemberId() }), "Listing published.");
}

async function remove(id) {
    await runAction(() => apiDelete("/listings/" + id), "Listing deleted.");
}

async function confirmSale(id, soldPrice) {
    await runAction(
        () => apiPost("/listings/" + id + "/confirm-sale", { sellerId: getCurrentMemberId(), soldPrice: Number(soldPrice) }),
        "Sale confirmed.");
}

// Runs one action, shows the API error (403/404/409/400) or a success message, then reloads the table.
async function runAction(action, successMessage) {
    showError("");
    showMessage("");
    try {
        await action();
        showMessage(successMessage);
    } catch (error) {
        showError(getErrorMessage(error));
    }
    await loadMyListings();
}

loadMemberPicker(loadMyListings).catch((error) => showError(getErrorMessage(error)));
void loadMyListings();
