# TixHub

Online ticket platform — organizers sell, customers buy, gate staff scan.

## How to run

**Prerequisites:** .NET 9 SDK, SQL Server LocalDB (included in VS) or Docker.

```bash
# 1. Clone and restore
cd TixHub
dotnet restore

# 2. Apply EF Core migrations (first time)
dotnet ef database update --project src/TixHub.Infrastructure --startup-project src/TixHub.API

# 3. Run
dotnet run --project src/TixHub.API
# → https://localhost:5001/swagger
```

**Swap to SQLite for quick local run** — change `appsettings.json`:
```json
"ConnectionStrings": { "TixHub": "Data Source=tixhub.db" }
```
and add `UseSqlite` in `InfrastructureServiceExtensions.cs`.

## Solution structure

```
TixHub/
├── src/
│   ├── TixHub.Domain/          # Aggregates, Entities, Value Objects, Domain Events
│   │   ├── Accounts/           # User aggregate
│   │   ├── Events/             # Event aggregate + TicketCategory
│   │   ├── Venues/             # Venue + Seat
│   │   ├── Orders/             # Order, Ticket, SeatReservation
│   │   └── Waitlist/           # WaitlistEntry
│   ├── TixHub.Application/     # Use-case handlers (Vertical Slices + CQRS via MediatR)
│   │   ├── Accounts/
│   │   ├── Venues/
│   │   ├── Events/
│   │   ├── Orders/
│   │   ├── GateCheckIn/
│   │   └── Common/             # IApplicationDbContext, validators, pipeline behaviors
│   ├── TixHub.Infrastructure/  # EF Core, JWT, BCrypt, Payment & Messaging simulators
│   └── TixHub.API/             # ASP.NET Core controllers, JWT middleware, Swagger
└── README.md
```

## Architecture decisions

| Decision | Choice | Why |
|---|---|---|
| Overall style | Clean Architecture | Domain rules isolated from frameworks; each layer depends only inward |
| Feature organization | Vertical Slice (per-feature handlers) | Adding a feature touches one folder, not five layers |
| In-process messaging | MediatR (commands + domain events) | Decouples aggregates from side-effects without a message broker |
| ORM | EF Core 9 | Owned-entity mapping keeps domain clean; migrations are version-controlled |
| Auth | JWT Bearer | Stateless; roles embedded in claims |
| Password storage | BCrypt work-factor 12 | NFR-9: passwords never stored readable |
| Payment/messaging | Simulators | SRS §2.1/2.2: 20 % decline, 5 % timeout, 10 % msg failure, idempotency |

## Key business rules implemented

| Rule | Where |
|---|---|
| BR-1 Seat single-owner | `CreateReservationCommandHandler` — LINQ conflict check |
| BR-2 10-min reservation | `SeatReservation.Duration` + expiry checked on every read |
| BR-3 Max 6 seats/customer/event | `CreateReservationCommandHandler` |
| BR-4 Pay exact total | `CheckoutCommandHandler` — total calculated from categories |
| BR-5 48-h cancel / 90% refund | `Order.Cancel()` |
| BR-6 Event cancel = 100% refund | `Order.RefundFull()` |
| BR-7 One-time admission | `Ticket.TryUse()` + EF Core row-version concurrency |
| BR-8 Waitlist FIFO / 15-min offer | `WaitlistEntry.OfferWindow` |
| BR-9 Early-bird price at reservation time | `TicketCategory.PriceAt(reservationTime)` |
| BR-10 Auto-close sales at event start | `Event.CloseSales()` (called by background job) |
| BR-11 Round-down refund | `Math.Floor` in `Order.Cancel()` |

## Milestones

| # | Features | Status |
|---|---|---|
| M1 Catalog | F1 Accounts, F2 Venues, F3 Events, F4 Discovery | ✅ Scaffolded |
| M2 Buying | F5 Reservation, F6 Payment, F7 (no PDF) | ✅ Scaffolded |
| M3 Delivery | F7 PDF, F11 Notifications, F12 Dashboard | 🔧 Interfaces ready |
| M4 Cancellations | F8 Order cancel, F9 Event cancel, F10 Waitlist | ✅ Domain logic done |
| M5 Gate (optional) | F13 Check-in | ✅ Scaffolded |
