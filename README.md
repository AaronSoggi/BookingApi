# Booking API

[![CI](https://github.com/AaronSoggi/BookingApi/actions/workflows/ci.yml/badge.svg)](https://github.com/AaronSoggi/BookingApi/actions/workflows/ci.yml)

An appointment booking API for a small business (a salon, clinic, tutor or consultant): customers pick a service, see free times, book and cancel; the owner manages services and bookings.

Built with **ASP.NET Core (.NET 10)**, **Entity Framework Core** and **SQL Server**, with automated tests, Docker and a GitHub Actions pipeline.

> **Live demo:** _add your Azure URL here_ · **API docs:** `/swagger`

---

## Features

- **Services:** list what can be booked, with duration and price
- **Availability:** free start times for a service on a given day, based on opening hours and existing bookings
- **Bookings:** book a slot and get a short reference (e.g. `BK-7F3K2Q`); look it up or cancel it with the reference and email
- **No double bookings:** overlapping bookings are rejected, even when two requests arrive at the same moment
- **Admin:** search bookings by date and status (paged), cancel any booking, add, update and retire services
- **Confirmation emails:** sent on booking and cancellation (logged in this demo, with a swappable sender)
- **Production basics:** consistent error responses (RFC 7807 problem details), validation, rate limiting on bookings, health check, retry on transient SQL errors

## Tech stack

| Area | Choice |
|---|---|
| API | ASP.NET Core 10, controllers |
| Data | EF Core 10, SQL Server (SQLite for local dev and tests) |
| Docs | OpenAPI + Swagger UI |
| Tests | xUnit, `WebApplicationFactory` integration tests |
| DevOps | Docker, Docker Compose, GitHub Actions |
| Hosting | Azure App Service + Azure SQL |

## Project structure

```
src/BookingApi
├── Controllers/       HTTP endpoints: thin, no business logic
├── Services/          Booking rules and service catalogue
├── Domain/            Entities and SlotCalculator (pure logic, unit tested)
├── Data/              EF Core DbContext and seed data
├── Contracts/         Request/response DTOs and mapping
├── Infrastructure/    Error handling, admin key filter, clock, email, DI setup
├── Options/           Strongly typed, validated configuration
└── wwwroot/           Front end (HTML, CSS, JavaScript)
tests/BookingApi.Tests
├── Unit/              SlotCalculator tests
└── Integration/       Full HTTP tests against an in-memory database
```

## Running it

### Quickest: SQLite, no setup

```bash
cd src/BookingApi
dotnet run
```

Swagger opens at `https://localhost:7180/swagger`. A local `booking-dev.db` file is created and seeded with three services and opening hours. The admin key in Development is `dev-only-admin-key`.

### With SQL Server in Docker

```bash
docker compose up --build
```

Then open `http://localhost:8080/swagger`. Admin key: `local-docker-admin-key`.

### Tests

```bash
dotnet test
```

## API overview

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/services` | Bookable services |
| GET | `/api/services/{id}/availability?date=2026-01-07` | Free start times |
| GET | `/api/opening-hours` | Opening hours (Monday first) |
| POST | `/api/bookings` | Book a slot |
| GET | `/api/bookings/{reference}?email=` | Look up a booking |
| POST | `/api/bookings/{reference}/cancel` | Cancel a booking |
| GET | `/api/admin/bookings?date=&status=&page=&pageSize=` | Search bookings 🔑 |
| POST | `/api/admin/bookings/{reference}/cancel` | Cancel any booking 🔑 |
| POST / PUT / DELETE | `/api/admin/services[/{id}]` | Manage services 🔑 |

🔑 = needs an `X-Api-Key` header.

## Design decisions

- **One bookable resource.** The business is one person or one room, so no two bookings may overlap whatever the service. Supporting several staff would mean adding a `StaffMember` and checking overlaps per person.
- **Times are business-local.** Bookings are stored in the business's time zone (`Business:TimeZone`), which is how owners and customers think about appointments. "Now" comes from an injected `TimeProvider`, so tests can freeze the clock.
- **Preventing double bookings.** The availability check and the insert run in a serializable transaction, so two simultaneous requests for the same slot can't both succeed: one gets a `409 Conflict`.
- **400 vs 409.** An invalid time (outside hours, in the past, off the 15-minute grid) is a `400`. A valid time that's already taken is a `409`, so a front end can show "pick another time".
- **Privacy.** Looking up or cancelling a booking needs the reference *and* email, and a wrong email returns the same `404` as a missing booking, so references can't be probed.
- **Admin auth is a shared API key.** It's enough for a single-owner demo. A real product would use JWT bearer tokens or Microsoft Entra ID.

## Database migrations

The SQL Server schema is managed with EF Core migrations:

```bash
dotnet tool install --global dotnet-ef
cd src/BookingApi
dotnet ef migrations add InitialCreate --output-dir Data/Migrations
```

Migrations are applied on startup. SQLite (local dev and tests) builds the schema directly from the model.

## Deploying to Azure

1. Create an **Azure SQL Database** and an **App Service** (Linux, .NET 10).
2. In the App Service configuration, set:
   - `ConnectionStrings__BookingDb`: the Azure SQL connection string
   - `Admin__ApiKey`: a long random value
3. Deploy with `dotnet publish` + the Azure CLI, or from Visual Studio / VS Code.

## Roadmap

- [ ] Front end: booking flow and admin page (plain HTML, CSS and JavaScript)
- [ ] Real email sending (Azure Communication Services or SendGrid)
- [ ] Multiple staff members
- [ ] Admin editing of opening hours and closed days (bank holidays)
