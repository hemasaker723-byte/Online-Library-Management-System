# Northgate Online Library Management System (OLMS) — ASP.NET Core Backend

Production-ready **ASP.NET Core 8 Web API** + **Entity Framework Core 8** + **Microsoft SQL Server** backend built strictly against the official **OLMS Software Requirements Specification (SRS v1.0)** and designed to integrate seamlessly with the existing React / TanStack Start frontend (`northgate-library-compass`).

## Architecture & Module Separation (NFR-18)

The solution is organized into clean, independent modules matching the SRS:

- `src/OLMS.Api/Domain/` — The 8 exact SRS entities (`MembershipType`, `User`, `Book`, `Loan`, `Reservation`, `Fine`, `Notification`, `ValidUniversityId`) and enums.
- `src/OLMS.Api/Data/` — `OlmsDbContext`, Fluent API entity configurations (unique/filtered indexes for DB-1 through DB-25), and `DbSeeder` (default membership types, librarian `LIB001`, demo member `20230001`, valid IDs, and sample books).
- `src/OLMS.Api/Common/` — JWT Bearer token service, `SlidingSessionMiddleware` (30-minute inactivity timeout + logout revocation, NFR-11), and `GlobalExceptionMiddleware`.
- `src/OLMS.Api/Modules/`
  - `Catalog/` — Public catalog search/filter + librarian book CRUD.
  - `Membership/` — Registration against `ValidUniversityIds`, PBKDF2 password hashing, login, logout, session profile, member list.
  - `Borrowing/` — Serializable transactional issue/return, FIFO waiting-list promotion on return, member loan renewal.
  - `Reservations/` — Serializable FIFO waiting-list reservations and in-website ready notifications.
  - `Fines/` — Idempotent daily scheduled job (`OverdueFineBackgroundService`) with missed-run catch-up (NFR-7, NFR-8) and manual payment recording.
  - `Administration/` — Data-driven membership policies (NFR-19) and valid university ID management.
- `tests/OLMS.Tests/` — xUnit test suite covering all modules, concurrency/business rules, idempotent fines, and missed-run catch-up.
- `frontend-integration/` — Drop-in `src/lib/api-client.ts` and `.env.example` for connecting `northgate-library-compass` to this API.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Microsoft SQL Server (LocalDB, SQL Server Express, or SQL Server Docker container)
- EF Core CLI tools: `dotnet tool install --global dotnet-ef`

## Setup & Running Locally

1. **Set the JWT signing key** (minimum 32 characters). For local development, `appsettings.Development.json` already provides a dev key; for staging/production, set the environment variable:
   ```bash
   export Jwt__Key="REPLACE_WITH_A_STRONG_32+_CHAR_SECRET_KEY"
   export ConnectionStrings__DefaultConnection="Server=localhost;Database=NorthgateOLMS;Trusted_Connection=True;TrustServerCertificate=True"
   ```

2. **Create and apply the initial EF Core migration**:
   ```bash
   cd src/OLMS.Api
   dotnet ef migrations add InitialCreate -o Data/Migrations
   dotnet ef database update
   ```
   *(On startup, `Program.cs` also automatically runs `MigrateAsync()` and seeds initial data.)*

3. **Run the API**:
   ```bash
   dotnet run --project src/OLMS.Api
   ```
   - Swagger UI: `https://localhost:7001/swagger` (or the HTTPS port printed in the console).
   - Default seeded accounts (matching the frontend's `DEMO_ACCOUNTS`):
     - **Librarian:** `LIB001` / `admin123`
     - **Member:** `20230001` / `member123`

4. **Run the Automated Tests**:
   ```bash
   dotnet test OLMS.sln
   ```

## Connecting the Frontend (`northgate-library-compass`)

1. Copy `frontend-integration/.env.example` to `.env` in the frontend root and set `VITE_API_BASE_URL` to your running API URL (e.g., `https://localhost:7001`).
2. Copy `frontend-integration/src/lib/api-client.ts` into `src/lib/api-client.ts`.
3. Update `src/lib/library-store.tsx` to call `olmsApi.*` methods instead of mutating `createMockData(today)`. All DTO property names (`id`, `title`, `author`, `isbn`, `category`, `language`, `year`, `status`, `universityId`, `borrowingLimit`, `loanPeriodDays`, `fineRatePerDay`, `isDefault`, `issueDate`, `dueDate`, `returnDate`, `overdueDays`, `amount`, `paymentDate`, `reservationId`, `read`, `createdDate`, `studentName`, `registered`) and action response shapes (`{ ok, data, message }` / `{ ok: false, reason }`) match the existing React components.

## API Endpoints Reference

| Module | Method & Route | Access | Purpose |
|---|---|---|---|
| Catalog | `GET /api/books` | Public | Search (`q`) & filter (`category`, `language`, `year`, `availability`) |
| Catalog | `GET /api/books/{id}` | Public | Get book details |
| Catalog | `POST /api/books` | Librarian | Add book (unique ISBN, starts `Available`) |
| Catalog | `PUT /api/books/{id}` | Librarian | Edit book metadata |
| Catalog | `DELETE /api/books/{id}` | Librarian | Delete book (refused if borrowed/reserved/has history) |
| Membership | `POST /api/auth/register` | Public | Register with valid university ID |
| Membership | `POST /api/auth/login` | Public | Login (Member & Librarian) |
| Membership | `POST /api/auth/logout` | Authenticated | Revoke current JWT token |
| Membership | `GET /api/auth/me` | Authenticated | Get current user profile |
| Membership | `GET /api/members` | Librarian | List all registered members |
| Borrowing | `GET /api/loans/my` | Member | View own active loans & history |
| Borrowing | `GET /api/loans/active` | Librarian | View all currently active loans |
| Borrowing | `POST /api/loans/issue` | Librarian | Issue book (transactional, checks fines/limit/Ready queue) |
| Borrowing | `POST /api/loans/{id}/return` | Librarian | Return book (promotes next FIFO reservation & notifies) |
| Borrowing | `POST /api/loans/{id}/renew` | Member | Renew own non-overdue, unreserved loan |
| Reservations | `POST /api/reservations` | Member | Reserve Borrowed/Ready book (FIFO queue) |
| Reservations | `GET /api/reservations/my` | Member | View own reservations & queue positions |
| Reservations | `GET /api/books/{bookId}/reservations` | Public | View waiting list for a book |
| Notifications | `GET /api/notifications/my` | Member | View own in-website notifications |
| Notifications | `PUT /api/notifications/{id}/read` | Member | Mark own notification as read |
| Fines | `GET /api/fines/my` | Member | View own fines |
| Fines | `GET /api/fines/unpaid` | Librarian | View unpaid fines (optional `?memberId=`) |
| Fines | `POST /api/fines/{id}/pay` | Librarian | Record manual fine payment |
| Fines | `POST /api/fines/run-daily-job` | Librarian | Manually trigger idempotent overdue fine job |
| Admin | `GET /api/policies` | Authenticated | List membership type policies |
| Admin | `PUT /api/policies/{id}` | Librarian | Update borrowing limit, loan period, fine rate |
| Admin | `GET /api/valid-ids` | Librarian | List valid university IDs |
| Admin | `POST /api/valid-ids` | Librarian | Add single valid university ID |
| Admin | `POST /api/valid-ids/bulk` | Librarian | Bulk add valid university IDs |
| Admin | `DELETE /api/valid-ids/{universityId}` | Librarian | Remove unregistered valid university ID |
