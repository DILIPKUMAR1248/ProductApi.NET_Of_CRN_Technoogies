# Product API

A RESTful ASP.NET Core 8 Web API for managing **Products** (with related **Items**), built with Clean
Architecture, JWT authentication, EF Core / SQL Server, FluentValidation, Swagger, and Docker.

## Tech Stack

- **Framework**: .NET 8 / ASP.NET Core Web API
- **Database**: SQL Server + Entity Framework Core 8
- **Auth**: JWT bearer tokens with refresh-token rotation
- **Validation**: FluentValidation
- **Docs**: Swagger / OpenAPI (Swashbuckle)
- **Testing**: xUnit, Moq, FluentAssertions, `WebApplicationFactory`
- **Logging**: Serilog (structured console logging)
- **Containerization**: Docker & Docker Compose
- **API Versioning**: Asp.Versioning (URL segment, `api/v1/...`)

## Project Structure

```
ProductApi.sln
src/
  API/              ASP.NET Core Web API (controllers, middleware, Program.cs)
  Application/      DTOs, service interfaces/implementations, validators, AutoMapper profiles
  Domain/           Entities (Product, Item, RefreshToken), domain exceptions
  Infrastructure/   EF Core DbContext, repositories, Unit of Work, JWT token service
tests/
  Application.Tests/  Unit tests for the service layer (mocked repositories)
  API.Tests/           Integration tests via WebApplicationFactory + EF Core InMemory
```

## Data Model

```sql
CREATE TABLE [dbo].[Product]
(
    [Id]           INT NOT NULL PRIMARY KEY IDENTITY (1,1),
    [ProductName]  NVARCHAR(255) NOT NULL,
    [CreatedBy]    NVARCHAR(100) NOT NULL,
    [CreatedOn]    DATETIME NOT NULL,
    [ModifiedBy]   NVARCHAR(100) NULL,
    [ModifiedOn]   DATETIME NULL
)

CREATE TABLE [dbo].[Item]
(
    [Id]         INT NOT NULL PRIMARY KEY IDENTITY (1,1),
    [ProductId]  INT NOT NULL FOREIGN KEY REFERENCES Product(Id),
    [Quantity]   INT NOT NULL
)
```

## Endpoints (v1)

| Method | Route                              | Auth | Description                        |
|--------|-------------------------------------|------|-------------------------------------|
| GET    | `/api/v1/products`                  | No   | Paged list, `?pageNumber&pageSize&search` |
| GET    | `/api/v1/products/{id}`             | No   | Get a single product                |
| POST   | `/api/v1/products`                  | Yes  | Create a product                    |
| PUT    | `/api/v1/products/{id}`             | Yes  | Update a product                    |
| DELETE | `/api/v1/products/{id}`             | Yes  | Delete a product                    |
| GET    | `/api/v1/products/{id}/items`       | No   | Get items (related resource) for a product |
| POST   | `/api/v1/products/{id}/items`       | Yes  | Add an item to a product            |
| DELETE | `/api/v1/products/items/{itemId}`   | Yes  | Delete an item                      |
| POST   | `/api/v1/auth/login`                | No   | Get access + refresh token          |
| POST   | `/api/v1/auth/refresh`              | No   | Rotate an expired access token      |

Demo login credentials (replace `AuthService` with a real user store for production):
`userName: admin`, `password: Password123!`

All error responses use a consistent JSON shape (`status`, `title`, `detail`/`errors`, `traceId`).

## Running Locally

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (local, Docker, or LocalDB)

### Steps

```bash
git clone <your-repo-url>
cd ProductApi

# restore & build
dotnet restore
dotnet build

# update the connection string in src/API/appsettings.Development.json if needed

# install the EF Core CLI tool once, if you don't have it
dotnet tool install --global dotnet-ef

# generate the initial migration (no migrations are checked in yet)
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/API

# create/update the database
dotnet ef database update --project src/Infrastructure --startup-project src/API

# run the API
dotnet run --project src/API
```

Swagger UI is available at `https://localhost:<port>/swagger` in the Development environment.

### Running with Docker Compose

```bash
docker compose up --build
```

This starts SQL Server and the API (`http://localhost:8080`). The API applies EF Core migrations
automatically on startup — **generate and commit the `InitialCreate` migration first** (see the
`dotnet ef migrations add` step above); `Database.Migrate()` only applies migrations that already
exist in the project, it does not generate them.

> ⚠️ Change `Jwt:Secret` and the SQL `sa` password before using this outside of local development.

## Running Tests

```bash
dotnet test
```

- `Application.Tests` – unit tests for `ProductService` using mocked `IUnitOfWork`/`IProductRepository`.
- `API.Tests` – integration tests that spin up the full API pipeline with an EF Core InMemory database.

## Design Notes

- **Clean Architecture**: `Domain` has no dependencies; `Application` depends only on `Domain`;
  `Infrastructure` implements `Application` interfaces (repositories, JWT, EF Core); `API` wires
  everything together and owns HTTP concerns.
- **Repository + Unit of Work**: generic `IRepository<T>` covers common CRUD; `IProductRepository`
  adds an eager-loading query for `Product.Items`. `IUnitOfWork` groups repositories behind a single
  `SaveChangesAsync`.
- **Validation**: FluentValidation validators are auto-discovered and run through ASP.NET Core's
  automatic model validation (`[ApiController]`), returning a consistent 400 payload.
- **Auth**: Demo `AuthService` issues a short-lived JWT access token plus an opaque refresh token
  stored server-side; `/auth/refresh` validates the expired access token's signature and rotates
  both tokens. Swap in a real identity provider for production.
- **Pagination**: `GET /api/v1/products` returns `PagedResult<T>` with page metadata; page size is
  capped at 100 to avoid unbounded queries.
- **Performance**: `AsNoTracking()` on read queries, indexes on `ProductName` and `ProductId`,
  response compression, and async I/O throughout.
