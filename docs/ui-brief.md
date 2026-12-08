# Front-end brief

Plain **HTML, CSS and JavaScript**, no framework. Files go in `src/BookingApi/wwwroot/`, so the API serves them itself: run the API and open `https://localhost:7180/`. Because it's the same origin, `fetch('/api/...')` just works with no CORS setup.

Suggested files:

```
wwwroot/
├── index.html      booking flow
├── manage.html     look up / cancel a booking
├── admin.html      admin bookings list
├── css/site.css
└── js/
    ├── api.js      one place for all fetch calls
    ├── booking.js
    ├── manage.js
    └── admin.js
```

Build it in this order. Each step is usable on its own.

---

## 1. `api.js`: a small fetch helper

One function that calls the API, parses JSON and turns error responses into a thrown `Error` with the API's message.

- Errors come back as **problem details**: `{ title, status, detail }`. Validation errors also have `errors: { fieldName: [messages] }`.
- Show `detail` to the user where it exists; it's written to be readable.
- Remember `fetch` does **not** throw on 4xx/5xx, so check `response.ok`.

## 2. Booking flow (`index.html`): the main page

1. **Choose a service.** `GET /api/services` and show cards with name, duration and price (format as £ with `Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' })`).
2. **Choose a date.** An `<input type="date">` with `min` set to today. Optionally show `GET /api/opening-hours` beside it.
3. **Choose a time.** `GET /api/services/{id}/availability?date=YYYY-MM-DD`. Show `slots` as buttons. Handle an empty list ("No times available, try another day").
4. **Your details.** A form with name and email, using HTML validation (`required`, `type="email"`).
5. **Book.** `POST /api/bookings` with JSON:
   ```json
   { "serviceId": 2, "start": "2026-01-07T09:30:00", "customerName": "...", "customerEmail": "..." }
   ```
   Use the `start` value **exactly as it came from the availability endpoint**.
6. **Confirmation.** Show the reference, service and time.

Errors to handle:
- **409**: the slot was just taken. Show a message and reload the times.
- **400**: show `detail`, or the field errors next to the inputs.
- **429**: "Too many attempts, please wait a minute."

## 3. Manage booking (`manage.html`)

- A form with reference and email: `GET /api/bookings/{reference}?email=...`
- Show the booking, with a **Cancel** button if its status is `Confirmed`. It calls `POST /api/bookings/{reference}/cancel` with `{ "customerEmail": "..." }`.
- Ask for confirmation before cancelling.

## 4. Admin (`admin.html`)

- Ask for the admin key once, keep it in `sessionStorage`, and send it as the `X-Api-Key` header.
- `GET /api/admin/bookings?date=&status=&page=1&pageSize=20`: a table with a date filter, a status dropdown (`Confirmed` / `Cancelled`) and Previous/Next paging using `totalPages`.
- A **Cancel** button per row: `POST /api/admin/bookings/{reference}/cancel`.
- On a **401**, clear the stored key and ask again.

## 5. Polish

- Responsive layout (CSS grid/flex, check it on mobile)
- Loading states (disable buttons while a request is in flight)
- Accessible: labels on every input, buttons that are real `<button>`s, visible focus styles
- Dates shown UK-style: `toLocaleDateString('en-GB', { weekday: 'long', day: 'numeric', month: 'long' })`

## JavaScript concepts this covers

`fetch` + `async/await`, error handling, DOM creation and event delegation, form validation, `URLSearchParams`, `sessionStorage`, modules (`<script type="module">`) and `Intl` formatting.
