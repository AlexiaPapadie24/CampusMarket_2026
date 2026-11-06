// T4 — Listings page: filters (category, min/max price) + pagination.
// Calls GET /listings?category=&minPrice=&maxPrice=&page=&pageSize=

const PAGE_SIZE = 10;
let currentPage = 1;

async function loadListings() {
    showError("");
    document.getElementById("loading").hidden = false;
    document.getElementById("empty").hidden = true;
    document.getElementById("table").hidden = true;

    const params = new URLSearchParams();
    const category = document.getElementById("category").value;
    const minPrice = document.getElementById("min-price").value;
    const maxPrice = document.getElementById("max-price").value;

    if (category) params.set("category", category);
    if (minPrice) params.set("minPrice", minPrice);
    if (maxPrice) params.set("maxPrice", maxPrice);
    params.set("page", currentPage);
    params.set("pageSize", PAGE_SIZE);

    try {
        const data = await apiGet("/listings?" + params.toString());
        renderListings(data);
    } catch (error) {
        showError(getErrorMessage(error));
    } finally {
        document.getElementById("loading").hidden = true;
    }
}

function renderListings(data) {
    const rows = document.getElementById("rows");
    rows.innerHTML = "";

    for (const listing of data.items) {
        const row = document.createElement("tr");
        row.innerHTML =
            '<td><a href="listing.html?id=' + listing.id + '"></a></td>' +
            "<td>" + listing.category + "</td>" +
            "<td>" + listing.condition + "</td>" +
            "<td>" + formatPrice(listing.askingPrice) + "</td>";
        row.querySelector("a").textContent = listing.title; // textContent: the title is user input
        rows.appendChild(row);
    }

    const totalPages = Math.max(1, Math.ceil(data.totalCount / data.pageSize));
    document.getElementById("page-info").textContent = "Page " + data.page + " of " + totalPages;
    document.getElementById("prev").disabled = data.page <= 1;
    document.getElementById("next").disabled = data.page >= totalPages;

    document.getElementById("empty").hidden = data.items.length > 0;
    document.getElementById("table").hidden = data.items.length === 0;
}

document.getElementById("filters").addEventListener("submit", (event) => {
    event.preventDefault();
    currentPage = 1; // new filters always start from the first page
    void loadListings();
});

document.getElementById("prev").addEventListener("click", () => {
    currentPage--;
    void loadListings();
});

document.getElementById("next").addEventListener("click", () => {
    currentPage++;
    void loadListings();
});

loadMemberPicker().catch((error) => showError(getErrorMessage(error)));
void loadListings();
