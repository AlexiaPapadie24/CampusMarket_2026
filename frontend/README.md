# CampusMarket frontend (Listings + Seller screens)

Plain HTML + JavaScript, no build step. Start the API first (`dotnet run --project src/CampusMarket.Api`, http://localhost:5080), then serve the `frontend` folder from one of the origins allowed in `appsettings.json` (`Cors:AllowedOrigins`):

- **VS Code + Live Server**: open the `frontend` folder, right-click `listings.html` → *Open with Live Server* (http://127.0.0.1:5500)
- **Rider**: right-click `listings.html` → *Open In → Browser* (http://localhost:63342)

Opening the file with a double click (`file://`) does not work: the API only accepts the origins in that list.

| Page | What it does | API calls |
|---|---|---|
| `listings.html` | Active listings, filters by category / min / max price, pagination | `GET /api/v1/listings` |
| `listing.html?id=...` | Details of one listing | `GET /api/v1/listings/{id}` |
| `my-listings.html` | The current member's listings: edit, publish, delete, confirm sale (SoldPrice) | `GET /api/v1/listings?sellerId=`, `POST .../publish`, `DELETE`, `POST .../confirm-sale` |
| `listing-form.html` | Create a draft (`POST /api/v1/listings`) or edit one (`?id=...`, `PUT`) | |

`js/api.js` holds every HTTP call and turns the API errors `{ code, message }` into a message on the page. The current member (no authentication) is chosen in the top-right list and saved in the browser under `currentMemberId`.
