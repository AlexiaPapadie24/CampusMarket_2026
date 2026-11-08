# CampusMarket frontend

Plain **HTML + CSS + JavaScript**, no build step and no framework. This keeps the project easy to
run for every team member and matches the static pages already used for the Listings and Seller
screens.

## Run it

Start the API first:

```bash
dotnet run --project src/CampusMarket.Api
```

Then serve this folder from one of the origins allowed in `src/CampusMarket.Api/appsettings.json`
(`Cors:AllowedOrigins`):

```bash
python3 -m http.server 5500 --directory frontend
```

Open `http://localhost:5500/`. The API URL is defined once in `js/api.js` as
`http://localhost:5080/api/v1`.

You can also use **VS Code + Live Server** on port 5500 or **Rider** (port 63342). Opening a page
directly with `file://` does not work because the API only accepts the configured origins.

## Pages

| Page | What it does | API calls |
|---|---|---|
| `index.html` | Home page with links to the main sections | `GET /members` |
| `listings.html` | Active listings, filters by category / min / max price, pagination | `GET /listings` |
| `listing.html?id=...` | Details of one listing | `GET /listings/{id}` |
| `my-listings.html` | The current member's listings: edit, publish, delete, confirm sale | `GET /listings?sellerId=`, `POST .../publish`, `DELETE`, `POST .../confirm-sale` |
| `listing-form.html` | Create a draft (`POST /listings`) or edit one (`?id=...`, `PUT`) | `GET /listings/{id}`, `POST`, `PUT` |
| `price-suggestion.html` | Price suggestion widget (T6) | `POST /listings/price-suggestion` |

## Current member

There is no authentication. The current member is selected in the top-right selector and saved in
the browser under `currentMemberId`.

## Errors and loading

`js/api.js` is the single place for HTTP calls. It maps the API error body `{ code, message }` to
a JavaScript `Error`, so each page can show the backend message. Pages keep their own loading and
empty states.

## Price suggestion (T6)

The widget asks for **category, condition, age in months and original price** and displays:

- the suggested price;
- the range `min`–`max`;
- the margin (`±RMSE`);
- the mode: `Model` or `Baseline`.

Until the ML.NET model is wired, the backend returns `mode: "baseline"`: it uses the average of
sold prices in the category, then active asking prices, and finally a deterministic
condition/age estimate. The UI always shows the disclaimer that the suggestion is **only a
guideline** and that the seller sets the final asking price.

## Reservations (T7) and UI domain rules (T8)
- `my-reservations.html`: the current member's reservations, 48h countdown, cancel.
- `js/reserve-widget.js`: "Reserve" panel for `listing.html?id=...`.
- `js/domain-rules.js`: the domain rules used by the UI (R5 max 3 active, R6 48h, R2-R4, seller actions, listing form limits).
- Run the UI rule tests: `node --test frontend/tests/*.test.js`
