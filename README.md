# Parcel Tracking API

A production-grade parcel tracking REST API built with ASP.NET Core 10 and Clean Architecture. Inspired by real carrier APIs (FedEx, UPS) — supports full parcel lifecycle management, tracking events, analytics, and proof of delivery.

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 10 Web API |
| Database | PostgreSQL + EF Core 10 (Npgsql) |
| Validation | FluentValidation 12.x |
| Documentation | Microsoft.AspNetCore.OpenApi + Scalar UI |
| Seed Data | Bogus 35.x |
| Health Checks | Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore |

## Architecture

Clean Architecture with 4 projects:

```
src/
├── ParcelTrackingAPI.Domain/          — Entities, Enums, Domain Exceptions
├── ParcelTrackingAPI.Application/     — Services, DTOs, Validators, StateMachine
├── ParcelTrackingAPI.Infrastructure/  — AppDbContext, EF Configurations, DataSeeder
└── ParcelTrackingAPI.API/             — Controllers, Middleware, Auth, Program.cs
```

Dependencies flow inward — outer layers know about inner layers, never the reverse.

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) running on `localhost:5432`

### 1. Clone the repository

```bash
git clone https://github.com/21heruvim/ParcelTrackingAPI.git
cd ParcelTrackingAPI
```

### 2. Create the database

```sql
CREATE DATABASE parceltracking_dev;
```

### 3. Configure the connection string

Edit `src/ParcelTrackingAPI.API/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=parceltracking_dev;Username=postgres;Password=YOUR_PASSWORD"
  },
  "ApiKey": "dev-api-key-12345"
}
```

### 4. Run

```bash
dotnet run --project src/ParcelTrackingAPI.API
```

On first launch the app will automatically:
- Apply EF Core migrations
- Seed 50 addresses, 200 parcels, and 30 watchers via Bogus

### 5. Explore

| URL | Description |
|---|---|
| `http://localhost:5010/scalar/v1` | Interactive API docs (Scalar UI) |
| `http://localhost:5010/health` | Health check |
| `http://localhost:5010/openapi/v1.json` | OpenAPI JSON schema |

## Authentication

All endpoints (except public tracking and health checks) require an API key header:

```
X-Api-Key: dev-api-key-12345
```

Unauthorized response:
```json
HTTP 401 Unauthorized
{
  "title": "Unauthorized",
  "status": 401,
  "detail": "API key is missing or invalid."
}
```

## API Overview

### Addresses — `/api/v1/addresses`

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/v1/addresses` | List all addresses |
| `GET` | `/api/v1/addresses/{id}` | Get address by ID |
| `POST` | `/api/v1/addresses` | Create address |
| `PUT` | `/api/v1/addresses/{id}` | Update address |
| `DELETE` | `/api/v1/addresses/{id}` | Delete address |

### Parcels — `/api/v1/parcels`

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/v1/parcels` | Register a new parcel |
| `GET` | `/api/v1/parcels` | List parcels (filters + cursor pagination) |
| `GET` | `/api/v1/parcels/exceptions` | Parcels with active exceptions |
| `GET` | `/api/v1/parcels/{id}` | Get parcel by ID |
| `PATCH` | `/api/v1/parcels/{id}` | Update status (JSON Patch, state machine validated) |
| `GET` | `/api/v1/parcels/{id}/events` | Tracking event history |
| `POST` | `/api/v1/parcels/{id}/events` | Add manual tracking event |
| `POST` | `/api/v1/parcels/{trackingNumber}/delivery-confirmation` | Confirm delivery (PoD) |
| `GET` | `/api/v1/parcels/{trackingNumber}/delivery-confirmation` | Get proof of delivery |
| `POST` | `/api/v1/parcels/{id}/exception` | Report delivery exception |
| `POST` | `/api/v1/parcels/{id}/retry` | Schedule retry delivery |
| `GET` | `/api/v1/parcels/{id}/delivery-estimate` | Get estimated delivery date |
| `PUT` | `/api/v1/parcels/{id}/delivery-estimate/recalculate` | Recalculate EDD |

### Public Tracking — `/api/tracking`

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/tracking/{trackingNumber}` | None | Public parcel lookup |

### Analytics — `/api/v1/analytics`

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/v1/analytics/delivery-stats` | Delivery summary (`?from=&to=`) |
| `GET` | `/api/v1/analytics/daily` | Daily stats (`?from=&to=`) |
| `GET` | `/api/v1/analytics/performance` | Performance metrics |
| `GET` | `/api/v1/analytics/exception-reasons` | Top exception reasons |
| `GET` | `/api/v1/analytics/service-breakdown` | Stats per service type |
| `GET` | `/api/v1/analytics/pipeline` | Real-time status snapshot |

### Health Checks

| Route | Description |
|---|---|
| `GET /health` | Full health report |
| `GET /health/live` | Liveness probe (process only) |
| `GET /health/ready` | Readiness probe (includes DB check) |

## Domain Model

### Parcel Status — State Machine

```
LabelCreated ──→ PickedUp ──→ InTransit ──→ OutForDelivery ──→ Delivered
      │              │             │                │
      └──────────────┴─────────────┴──→ Exception ──→ Returned
```

Terminal statuses: `Delivered`, `Returned` — no further transitions allowed.

### Service Types & Estimated Delivery

| Service | Domestic | International |
|---|---|---|
| Economy | 5–7 days | +3–5 days |
| Standard | 3–5 days | +3–5 days |
| Express | 1–2 days | +3–5 days |
| Overnight | 1 day | +3–5 days |

### Tracking Number Format

`PKT` + 12 random alphanumeric characters — e.g. `PKT7G4KM2XB9NQ1`

## Configuration Reference

### `appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=parceltracking;Username=postgres;Password=YOUR_PASSWORD"
  },
  "ApiKey": "your-api-key-change-in-production"
}
```

### Environment Variables (alternative to appsettings)

```bash
ConnectionStrings__DefaultConnection="Host=...;Database=...;Username=...;Password=..."
ApiKey="your-secret-api-key"
```

### Rate Limiting

Fixed window: **100 requests/min per IP**. Exceeding returns `HTTP 429` with `X-RateLimit-Limit` and `X-RateLimit-Reset` headers.

## Project Structure

```
src/
├── ParcelTrackingAPI.Domain/
│   ├── Entities/          Address, Parcel, TrackingEvent, DeliveryConfirmation,
│   │                      ParcelContentItem, ParcelWatcher
│   ├── Enums/             ParcelStatus, ServiceType, EventType, ExceptionReason,
│   │                      WeightUnit, DimensionUnit
│   └── Exceptions/        DomainException, InvalidStatusTransitionException,
│                          TerminalStatusException
│
├── ParcelTrackingAPI.Application/
│   ├── DTOs/              Request/Response models, QueryParams, PagedResult<T>
│   ├── Interfaces/        IApplicationDbContext
│   ├── Services/          AddressService, ParcelService, TrackingEventService,
│   │                      DeliveryService, AnalyticsService, EstimatedDeliveryService
│   ├── StateMachine/      ParcelStateMachine
│   └── Validators/        FluentValidation validators for all requests
│
├── ParcelTrackingAPI.Infrastructure/
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   └── Configurations/  EF Core Fluent API per entity
│   ├── Migrations/
│   └── Seed/              DataSeeder (Bogus)
│
└── ParcelTrackingAPI.API/
    ├── Controllers/       AddressesController, ParcelsController,
    │                      TrackingController, AnalyticsController
    ├── Middleware/        ApiKeyAuthenticationHandler, ExceptionHandlingMiddleware,
    │                      CorrelationIdMiddleware
    ├── Extensions/        ServiceExtensions, SwaggerExtensions
    └── Program.cs
```

## Error Handling

All errors follow **RFC 7807 Problem Details**:

```json
{
  "type": "https://httpstatuses.com/404",
  "title": "Not Found",
  "status": 404,
  "detail": "Parcel with ID 'abc-123' was not found."
}
```

| Code | Situation |
|---|---|
| `400` | Validation error |
| `401` | Missing or invalid API key |
| `404` | Resource not found |
| `409` | Conflict (e.g. delivery already confirmed) |
| `422` | Invalid state machine transition |
| `429` | Rate limit exceeded |
| `500` | Unhandled server error |

## Migrations

```bash
# Install EF tools (once)
dotnet tool install --global dotnet-ef

# Add a new migration
dotnet ef migrations add MigrationName \
  --project src/ParcelTrackingAPI.Infrastructure \
  --startup-project src/ParcelTrackingAPI.API

# Apply migrations manually
dotnet ef database update \
  --project src/ParcelTrackingAPI.Infrastructure \
  --startup-project src/ParcelTrackingAPI.API
```

Migrations are also applied automatically on startup via `db.Database.MigrateAsync()`.
