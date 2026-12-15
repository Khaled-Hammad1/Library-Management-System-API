# Library Management System API

A RESTful backend for managing library resources, members, borrowing transactions, and reporting. Built with ASP.NET Core Web API, Entity Framework Core, and SQL Server, the application provides endpoints for a React frontend and supports JWT-based authentication with cookie-based session restoration.

![.NET](https://img.shields.io/badge/.NET-10-512BD4) ![C%23](https://img.shields.io/badge/C%23-Backend-239120) ![Database](https://img.shields.io/badge/Database-SQL%20Server-CC2927) ![API](https://img.shields.io/badge/API-REST-0078D4)

## Features

- **Authentication:** registration, login, logout, JWT issuance, password hashing, and cookie-based session restoration.
- **Library catalog:** manage books, magazines, and newspapers; search by title, author, or publication year; filter by item type and availability.
- **Member management:** create, update, delete, and look up members, with automatically generated membership IDs on creation.
- **Borrowing and returns:** check availability, calculate due dates, update item availability, and calculate overdue fines.
- **Reports:** borrowing statistics, popular items, member activity, and recorded fines over time.
- **API documentation:** interactive Swagger UI in the development environment.

## Technology Stack

| Technology | Purpose |
| --- | --- |
| C# / .NET 10 | Application development |
| ASP.NET Core Web API | REST endpoints and middleware |
| Entity Framework Core 10 | ORM and database access |
| SQL Server | Relational database |
| LINQ | Queries and report aggregation |
| JWT Bearer / Cookie Authentication | Identity and session handling |
| ASP.NET Core PasswordHasher | Password hashing and verification |
| Dependency Injection | Dependency management |
| Swagger / OpenAPI | API documentation |

## Architecture

The current implementation uses a controller-based architecture with direct EF Core access through an injected `LibraryDbContext`. Controllers contain request handling and business logic; there is no separate service or repository abstraction.

```mermaid
flowchart TD
    A[React Client / API Consumer] --> B[ASP.NET Core Middleware]
    B --> C[API Controllers]
    C --> D[LibraryDbContext]
    D --> E[Entity Framework Core]
    E --> F[(SQL Server)]
```

## Project Structure

```text
Library-Management-System-API/
├── Create table.sql
├── README.md
├── WebApplication1.slnx
└── WebApplication1/
    ├── Controllers/
    │   ├── AuthController.cs
    │   ├── BorrowingRepo.cs
    │   ├── LibraryRepo.cs
    │   ├── MemberRepo.cs
    │   └── ReportRepo.cs
    ├── Properties/
    │   └── launchSettings.json
    ├── wwwroot/images/
    ├── Borrowing.cs
    ├── LibraryItem.cs
    ├── Member.cs
    ├── Data.cs
    ├── Program.cs
    ├── appsettings.json
    └── WebApplication1.csproj
```

## Database Design

```mermaid
erDiagram
    Members ||--o{ Borrowings : makes
    LibraryItems ||--o{ Borrowings : appears_in
    Members {
        int Id PK
        string Name
        string Email
        string PhoneNumber
        string MembershipId UK
        string RoleOfMem
        string PasswordHash
    }
    LibraryItems {
        int Id PK
        string Title
        string ItemType
        string AuthorPublisher
        int YearOfPublication
        bool IsAvailable
        string ISBN
        int NumberOfPages
        int IssueNumber
        string Category
        datetime PublicationDate
        string Region
        string ImageUrl
    }
    Borrowings {
        int Id PK
        int MemberId FK
        int ItemId FK
        datetime BorrowDate
        datetime DueDate
        datetime ReturnDate
        decimal Fine
    }
```

The diagram reflects the current C# models. The included SQL script requires the schema updates described below.

## Getting Started

### Prerequisites

- .NET 10 SDK
- SQL Server (including LocalDB on Windows, if preferred)
- SQL Server Management Studio or another SQL client
- Git (if cloning the repository)

### 1. Open the project

Clone the repository using its GitHub clone URL, or extract the source archive. Open a terminal in the repository root.

### 2. Prepare the database

Create a database named `project1`, then execute `Create table.sql` against your SQL Server instance.

**Important:** the included SQL script predates the current models. For a fresh, empty database, execute the following additional statements after the script:

```sql
USE project1;
ALTER TABLE Members ADD PasswordHash NVARCHAR(512) NOT NULL;
ALTER TABLE LibraryItems ADD ImageUrl NVARCHAR(2048) NULL;
```

For an existing database with members, plan a password-hash migration or account reset instead of applying the first statement directly.

### 3. Configure the application

Use .NET User Secrets for local development. Run these commands from the repository root (PowerShell example):

```powershell
$project = "WebApplication1/WebApplication1.csproj"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" 'Server=(localdb)\MSSQLLocalDB;Database=project1;Integrated Security=True;TrustServerCertificate=True' --project $project
dotnet user-secrets set "Jwt:Issuer" "LibraryAPI" --project $project
dotnet user-secrets set "Jwt:Audience" "LibraryFrontend" --project $project
$key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set "Jwt:Key" $key --project $project
```

Adjust the connection string for your SQL Server instance. Never commit real credentials or JWT signing keys. The development certificate can be trusted using `dotnet dev-certs https --trust`.

### 4. Restore and run

```bash
dotnet restore WebApplication1/WebApplication1.csproj
dotnet run --project WebApplication1/WebApplication1.csproj --launch-profile https
```

Swagger UI: <https://localhost:7000/swagger>

The development launch profile also listens on `http://localhost:5121`. CORS allows the React development origin `http://localhost:5173`. The frontend source is not included in this backend repository.

## Authentication and Authorization

The API supports two roles: `Admin` and `Member`. Public registration creates a `Member` account. Administrative accounts must be provisioned through a trusted process; the repository does not include an initial administrator seed.

Login verifies the password hash, returns a JWT valid for two hours, and creates a persistent authentication cookie with a seven-day expiration and sliding renewal. `RestoreSession` uses the cookie to issue a fresh JWT after rechecking the account. Protected API endpoints use JWT Bearer authentication by default.

```http
Authorization: Bearer <access-token>
```

Logout clears the authentication cookie; it does not revoke previously issued JWTs.

## API Reference

All routes use the `/api` prefix. Access labels describe the authorization attributes in the current source, not a recommended production policy.

### Authentication — `/api/Auth`

| Method | Route | Access |
| --- | --- | --- |
| POST | `/Register` | Public |
| POST | `/Login` | Public |
| POST | `/RestoreSession` | Cookie |
| POST | `/Logout` | Public |

### Library Items — `/api/LibraryRepo`

| Method | Route | Access |
| --- | --- | --- |
| POST | `/AddItem` | Admin |
| PUT | `/UpdateItem/{id}` | Admin |
| DELETE | `/DeleteItem/{id}` | Admin |
| GET | `/ListItems` | Public |
| GET | `/AvailableItems` | Public |
| GET | `/SearchByYear/{year}` | Public |
| GET | `/SearchByTitle?search=value` | Public |
| GET | `/SearchByAuthor?search=value` | Public |
| GET | `/FilterByType/{type}` | Public |

### Members — `/api/MemberRepo`

| Method | Route | Access |
| --- | --- | --- |
| GET | `/ListMember` | Admin |
| POST | `/AddMember` | Admin |
| PUT | `/UpdateMember/{id}` | Admin |
| DELETE | `/DeleteMember/{id}` | Admin |
| GET | `/ShowBorrowingHistory/{memberId}` | Public |
| GET | `/GetMemberByEmail/{email}` | Public |

### Borrowings — `/api/BorrowingRepo`

| Method | Route | Access |
| --- | --- | --- |
| POST | `/BorrowItem/{itemId}/{durationDays}` | Member |
| PUT | `/ReturnItem/{borrowingId}` | Member |
| GET | `/AllBorrowings` | Admin |
| GET | `/ActiveBorrowings/{memberId}` | Public |

### Reports — `/api/ReportRepo`

All reporting endpoints require the `Admin` role.

| Method | Route | Description |
| --- | --- | --- |
| GET | `/MostBorrowedItem` | Most frequently borrowed item |
| GET | `/TotalFines` | Sum of recorded fines |
| GET | `/MembersWithMostBorrowings` | A member with the highest borrowing count |
| GET | `/PopularItems` | Top five borrowed items |
| GET | `/BorrowedItemsPerType` | Borrowing counts by item type |
| GET | `/FinesOverTime` | Recorded fines grouped by return date |

## Example Requests

Register a member:

```http
POST /api/Auth/Register
Content-Type: application/json

{
  "name": "Example Member",
  "email": "member@example.com",
  "phoneNumber": "0591234567",
  "password": "ExamplePassword123!"
}
```

Login:

```http
POST /api/Auth/Login
Content-Type: application/json

{
  "email": "member@example.com",
  "password": "ExamplePassword123!"
}
```

Borrow item 3 for 14 days (using a Member JWT):

```http
POST /api/BorrowingRepo/BorrowItem/3/14
Authorization: Bearer <access-token>
```

Return borrowing record 1:

```http
PUT /api/BorrowingRepo/ReturnItem/1
Authorization: Bearer <access-token>
```

## Business Rules

- An unavailable item cannot be borrowed, and borrowing duration must be positive.
- The borrowing member ID is obtained from the authenticated user's claims.
- The due date is calculated from the borrowing date and requested duration.
- Borrowing marks an item unavailable; returning marks it available again.
- An already returned borrowing cannot be returned twice.
- Overdue fines are calculated as `max(0, late calendar days) × 5.00`.
- Members with existing borrowing records cannot be deleted.
- Reports summarize recorded fines, not verified payments; payment processing is not implemented.

## Known Limitations and Planned Improvements

This repository is a development project and requires further hardening before production deployment.

- Synchronize the database creation script with the current models and introduce EF Core migrations.
- Enable `HttpOnly` on the authentication cookie (currently disabled in `Program.cs`) and review CSRF protection.
- Protect member lookup and borrowing-history endpoints; enforce ownership checks when returning items.
- Use response DTOs to prevent password hashes and other sensitive member fields from being serialized.
- Add concurrency protection to prevent simultaneous borrowing of the same item.
- Strengthen database constraints, input validation, centralized error handling, and automated tests.
- Separate business logic into application services as the project grows.

