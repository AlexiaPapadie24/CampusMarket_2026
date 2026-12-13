# CampusMarket – React frontend

React 18 + Vite, plain CSS, React Router (hash routes like `/#/board`). The app includes the campus
noticeboard, seller screens, member messaging and the advisory price guide, plus member registration and sign-in.

## Run it
1. Start the API: `dotnet run --project src/CampusMarket.Api` (http://localhost:5080; SQLite is the default provider)
2. In this folder, once: `npm install`
3. `npm run dev`, then open http://localhost:5173

Checks (the same ones the `Frontend` GitHub workflow runs): `npm run lint` (ESLint), `npm test` (node --test), `npm run build`.

Port 5173 is in the API's `Cors:AllowedOrigins` (`appsettings.json`).

The repository includes a sanitized SQLite template with sample member profiles and listings, but no sign-in accounts. On a fresh checkout, copy it once to the ignored local database before starting the API:

```powershell
Copy-Item src\CampusMarket.Api\campusmarket-demo.db src\CampusMarket.Api\campusmarket.db
```

Register with your own email to test authentication. The local database is ignored by Git, so each teammate's account data stays local.

## Member accounts

- Register at `/#/register`, sign in at `/#/login`, and use `/#/confirm-email` or `/#/recover-password` for account recovery.
- Opening `/#/flyer` or editing `/#/flyer/:id` while signed out redirects to sign-in, then returns to the requested flyer page.
- Passwords must be at least 8 characters. Sessions use an HttpOnly cookie; every state-changing request includes an anti-forgery token.
- Email confirmation and password-reset links are sent by the API through Brevo's transactional email API. Configure the Brevo API key in .NET User Secrets or environment variables; tokens are never returned by the API or displayed on the page.
- Listing and reservation writes require a signed-in member. The API takes the seller or buyer identity from the session cookie, checks listing ownership, and returns `401` or `403` instead of trusting ids sent by the browser. `GET /api/v1/me/reservations` returns only the current member's reservations.

## Screens
| Route | Task | API calls |
|---|---|---|
| `/board` | T4 – active listings, category + min/max price filters, pagination | `GET /api/v1/listings` |
| `/board/:id` | T4 – details of one listing | `GET /api/v1/listings/{id}` |
| `/stall` | T5 – my listings in 4 columns (Draft, Active, Reserved, Sold): edit, publish, unpublish, delete, confirm sale | `GET /listings?sellerId=` (owner session), `POST …/publish`, `POST …/unpublish`, `DELETE`, `POST …/confirm-sale` |
| `/flyer`, `/flyer/:id` | T5 – create a draft / edit, with a live preview | `POST /api/v1/listings`, `PUT /api/v1/listings/{id}` |
| `/reservations` | T7 – current member's reservations, 48h countdown and cancel | `GET /api/v1/me/reservations`, `POST /api/v1/reservations/{id}/cancel` |
| `/price-suggestion` | T6 – advisory price, range, ±RMSE, ML.NET model trained on sold listings (demo snapshot), with condition/age-aware fallback and a bottom-right price helper popup | `POST /api/v1/listings/price-suggestion` |
| `/messages` | Inbox, conversations and unread counts | `GET /api/v1/messages/conversations`, `GET/POST /api/v1/listings/{id}/messages`, `POST /api/v1/messages/conversations/{listingId}/{otherMemberId}/read` |
| `/register`, `/login` | Member account creation and sign-in | `/api/v1/auth/register`, `/api/v1/auth/login` |
| `/confirm-email`, `/recover-password` | Email confirmation and password recovery | `/api/v1/auth/confirm-email`, `/api/v1/auth/forgot-password`, `/api/v1/auth/reset-password` |

## Files
- `src/api.js` – API calls; every call sends the session cookie, every write also sends the anti-forgery token; readable messages from `{ code, message }`
- `src/constants.js` – categories, conditions, price format, discount, the look of each flyer
- `src/auth/AuthContext.jsx` – current account session
- `src/components/Layout.jsx` – masthead and account controls
- `src/components/MainNav.jsx` – screen tabs; on phones they fold into a hamburger "Menu" button
- `src/components/Flyer.jsx` – one listing drawn as a flyer (used on the board and in the live preview)
- `src/components/PriceChat.jsx` – bottom-right price-guide helper popup (open/close, messages, quick questions)
- `src/priceGuideChat.js` – deterministic answers used by the helper; no external chatbot service
- `src/components/Toast.jsx` – short success / error message
- `src/pages/*.jsx` – one component per screen (`useState` for data, `useEffect` to load it)
- `src/styles.css` – all styles
