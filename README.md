# StayFlow — Hotel Reservation & Management System

**StayFlow** is a full-stack hotel reservation and management platform built with **.NET 10 (Clean Architecture)**, **ADO.NET / MySQL 8.0**, a **React 19 + TypeScript + Vite** web application, and a **WPF** desktop reception client.

It covers the complete hospitality workflow: public room discovery and online booking, dynamic cumulative pricing, atomic double-booking prevention, HMAC-signed QR code PDF vouchers, check-in/check-out & payment tracking, automated background alerts and email outbox delivery, and a dedicated staff/admin back-office.

---

## Key Features

- **Public Front-Office & Client Portal (Web SPA)**
  - Browse room categories, photos, amenities, and real-time availability by date range and guest count.
  - Dynamic pricing calculation (base rate + cumulative seasonal, weekend, last-minute, and loyalty rules).
  - Self-service account registration, online booking, booking cancellation, and downloadable **PDF booking voucher with an embedded signed QR code**.
- **Reception & Admin Back-Office (Web SPA + WPF Desktop)**
  - Full stay lifecycle: confirm reservation, register payments (`Especes`, `Carte`, `Virement`), check-in (standard or **QR code verification**), check-out (enforcing zero remaining balance), and payment refunds.
  - Real-time KPI dashboard (occupancy, revenue, alerts, room status) and operational alerts (`ImpayeEnRetard`, `ArriveeDemain`, `Surreservation`, `ChambreANettoyer`).
  - Full CRUD management for room types, room images, rooms, pricing rules, clients, and staff accounts (activate/deactivate without destructive user deletion).
- **Concurrency & Data Integrity**
  - Atomic database transactions (`IUnitOfWork`) combined with a MySQL `UNIQUE (ChambreId, Date)` constraint on `NuitsChambre` prevent double-booking even under concurrent requests.
  - Parameterized ADO.NET SQL queries throughout (no EF Core, no raw string interpolation in SQL).
- **Security & Background Processing**
  - JWT Bearer authentication with role-based authorization (`Client`, `Receptionniste`, `Admin`).
  - PBKDF2-HMAC-SHA256 password hashing (100,000 iterations) and HMAC-SHA256 signed QR tokens.
  - Hosted `BackgroundService` workers for asynchronous SMTP email outbox delivery (`EmailOutboxWorker`) and automated alert generation (`AlerteWorker`).

---

## Architecture & Solution Structure

StayFlow follows **Clean Architecture** with strict unidirectional dependencies (`Domain` has zero external dependencies; `Application` depends only on `Domain`; `Infrastructure` implements `Application` abstractions).

```text
HotelReservation/
├── HotelReservation.Domain/          # 12 domain entities, 10 enums, encapsulated invariants & state transitions
├── HotelReservation.Application/     # Use-case services, pricing engine (Strategy + Factory), PDF/QR voucher, abstractions
├── HotelReservation.Infrastructure/  # Parameterized ADO.NET repositories (MySqlConnector), UnitOfWork, PBKDF2, HMAC QR, SMTP
├── HotelReservation.Web/             # ASP.NET Core 10 REST API, JWT auth, Swagger, BackgroundServices, serves built React SPA
├── HotelReservation.Desktop/         # WPF (.NET 10 Windows) back-office client consuming the REST API
├── HotelReservation.Tests/           # xUnit unit & WebApplicationFactory API integration tests
├── frontend/                         # React 19 + TypeScript + Vite 8 SPA (public site, client portal, staff/admin UI)
├── Database/Scripts/                 # MySQL 8.0 DDL (001_InitialCreate.sql) & idempotent demo data (002_DemoData.sql)
├── deploy/nginx/                     # Reverse proxy location fragment for subpath hosting (/stayflow/)
├── docs/                             # REST API reference (API.md) & Postman collection
├── Dockerfile                        # Multi-stage build (Node/pnpm -> .NET 10 SDK -> ASP.NET 10 runtime)
├── compose.prod.yaml                 # Production Docker Compose (app + isolated MySQL 8.0)
└── DEPLOYMENT.md                     # Step-by-step VPS production deployment & operations guide
```

---

## UML Diagrams

### Domain & Pricing Class Diagram
![StayFlow Class Diagram](docs/diagrams/class-diagram.jpg)

### Use Case Diagram — Front-Office (React SPA + REST API)
![StayFlow Front-Office Use Case Diagram](docs/diagrams/use-case-front-office.jpg)

### Use Case Diagram — Back-Office (WPF Desktop & Web Admin)
![StayFlow Back-Office Use Case Diagram](docs/diagrams/use-case-back-office.jpg)

---

## Tech Stack

| Layer / Project | Technologies |
| :--- | :--- |
| **Domain** | C# / .NET 10 (pure domain model, zero external packages) |
| **Application** | .NET 10, `QRCoder 1.9.0`, custom `%PDF-1.4` voucher generator, Strategy/Factory pricing engine |
| **Infrastructure** | .NET 10, ADO.NET, `MySqlConnector 2.6.2`, PBKDF2-HMAC-SHA256, HMAC-SHA256, `SmtpClient` |
| **Web API** | ASP.NET Core 10, `JwtBearer`, `Swashbuckle` (Swagger in Dev), `BackgroundService` workers |
| **Frontend (Web)** | React 19, TypeScript 5.7, Vite 8, React Router 7, `react-hook-form`, `zod`, `lucide-react`, `recharts`, `pnpm 12.3.4` |
| **Desktop** | WPF (.NET 10 Windows), `CommunityToolkit.Mvvm 8.4.2`, `HttpClient` |
| **Database** | MySQL 8.0 (12 normalized tables with unique constraints and foreign keys) |
| **Testing** | xUnit 2.9, `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`) |
| **DevOps** | Docker multi-stage build, Docker Compose, Nginx reverse proxy |

---

## Local Development Setup

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [MySQL 8.0](https://dev.mysql.com/downloads/)
- [Node.js 22+](https://nodejs.org/) and `pnpm 12.3.4` (`corepack enable && corepack prepare pnpm@12.3.4 --activate`)

### 1. Initialize the MySQL Database
Create the `hotel_reservation` database and run the schema script:

```sql
CREATE DATABASE IF NOT EXISTS hotel_reservation CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

```bash
mysql -u root -p hotel_reservation < Database/Scripts/001_InitialCreate.sql
```

*(Optional)* Load the idempotent demo dataset:

```bash
mysql -u root -p hotel_reservation < Database/Scripts/002_DemoData.sql
```

### 2. Configure User Secrets (`HotelReservation.Web`)
Never commit credentials to `appsettings.json`. Use .NET User Secrets for local development:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=hotel_reservation;User=root;Password=YOUR_MYSQL_PASSWORD;" --project HotelReservation.Web
dotnet user-secrets set "Jwt:Key" "YOUR_STRONG_JWT_SECRET_AT_LEAST_32_CHARS" --project HotelReservation.Web
dotnet user-secrets set "QrSecurity:SecretKey" "YOUR_STRONG_QR_HMAC_SECRET_AT_LEAST_16_CHARS" --project HotelReservation.Web
dotnet user-secrets set "BootstrapAdmin:Email" "admin@stayflow.local" --project HotelReservation.Web
dotnet user-secrets set "BootstrapAdmin:Password" "YOUR_STRONG_ADMIN_PASSWORD" --project HotelReservation.Web
```

*(Optional SMTP for real email delivery)*:
```bash
dotnet user-secrets set "Smtp:Host" "smtp.example.com" --project HotelReservation.Web
dotnet user-secrets set "Smtp:Port" "587" --project HotelReservation.Web
dotnet user-secrets set "Smtp:Username" "your-email@example.com" --project HotelReservation.Web
dotnet user-secrets set "Smtp:Password" "YOUR_SMTP_APP_PASSWORD" --project HotelReservation.Web
dotnet user-secrets set "Smtp:From" "no-reply@stayflow.local" --project HotelReservation.Web
```

### 3. Run the Backend API
```bash
dotnet run --project HotelReservation.Web/HotelReservation.Web.csproj
```
- API & built SPA: `http://localhost:5041`
- Swagger UI (Development only): `http://localhost:5041/swagger`

### 4. Run the Frontend Dev Server (with Hot Reload)
```bash
cd frontend
pnpm install --frozen-lockfile
pnpm dev
```
Vite proxies `/api` requests automatically to the local ASP.NET Core backend.

### 5. Run the WPF Desktop Client (Windows)
In a separate terminal while the Web API is running:

```powershell
$env:ApiBaseUrl = "http://localhost:5041/"
dotnet run --project HotelReservation.Desktop/HotelReservation.Desktop.csproj
```

---

## Testing

Run the full xUnit suite (domain invariants, pricing strategies, booking/stay/payment services, and API integration tests):

```bash
dotnet test
```

Build and type-check the frontend:

```bash
cd frontend
pnpm run build
```

---

## API Documentation

- Full endpoint reference (routes, roles, request/response schemas, error codes): [`docs/API.md`](docs/API.md)
- Ready-to-import Postman collection: [`docs/postman/HotelReservation.postman_collection.json`](docs/postman/HotelReservation.postman_collection.json)

---

## Production Deployment

The `prod` branch is configured for containerized deployment behind an Nginx reverse proxy (including subpath hosting under `/stayflow/`):

- Multi-stage [`Dockerfile`](Dockerfile) builds the React SPA into `HotelReservation.Web/wwwroot/app`, publishes the .NET 10 backend, and runs as a non-root user.
- [`compose.prod.yaml`](compose.prod.yaml) provisions the app container and an isolated MySQL 8.0 container with persistent volumes and health checks.
- See [`DEPLOYMENT.md`](DEPLOYMENT.md) and [`.env.example`](.env.example) for complete setup, secret generation, Nginx integration, backup, and rollback instructions.
