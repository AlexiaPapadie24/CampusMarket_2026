# CampusMarket – React frontend: Listings (T4) and Seller (T5) screens

React 18 + Vite, plain CSS, React Router (hash routes like `/#/board`). Design: the campus noticeboard,
with listings as pinned flyers and tear-off tabs.

## Run it
1. Start the API: `dotnet run --project src/CampusMarket.Api` (http://localhost:5080)
2. In this folder, once: `npm install`
3. `npm run dev`, then open http://localhost:5173

Port 5173 is in the API's `Cors:AllowedOrigins` (`appsettings.json`).

## Screens
| Route | Task | API calls |
|---|---|---|
| `/board` | T4 – active listings, category + min/max price filters, pagination | `GET /api/v1/listings` |
| `/board/:id` | T4 – details of one listing | `GET /api/v1/listings/{id}` |
| `/stall` | T5 – my listings in 4 columns (Draft, Active, Reserved, Sold): edit, publish, delete, confirm sale | `GET /listings?sellerId=`, `POST …/publish`, `DELETE`, `POST …/confirm-sale` |
| `/flyer`, `/flyer/:id` | T5 – create a draft / edit, with a live preview | `POST /api/v1/listings`, `PUT /api/v1/listings/{id}` |

## Files
- `src/api.js` – every HTTP call, readable messages from `{ code, message }`, current member saved in the browser
- `src/constants.js` – categories, conditions, price format, discount, the look of each flyer
- `src/components/Layout.jsx` – masthead, "You are" picker, tabs; passes `memberId` and `members` with `<Outlet context>`
- `src/components/Flyer.jsx` – one listing drawn as a flyer (used on the board and in the live preview)
- `src/components/Toast.jsx` – short success / error message
- `src/pages/*.jsx` – one component per screen (`useState` for data, `useEffect` to load it)
- `src/styles.css` – all styles
