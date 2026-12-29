# TaskTracker

[![CI](https://github.com/alikassem877/TaskTracker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/alikassem877/TaskTracker/actions/workflows/ci.yml)

A full-stack task management application built with ASP.NET Core, React, TypeScript, and PostgreSQL.

## Live Demo

- **Frontend:** https://tasktracker71.netlify.app
- **Backend API:** https://tasktracker-api-botc.onrender.com
- **Health Check:** https://tasktracker-api-botc.onrender.com/health

A separate full-stack implementation using Spring Boot, Angular, and PostgreSQL is available at [tasktracker-spring](https://github.com/alikassem877/tasktracker-spring).

## Features

- User registration and JWT authentication.
- Password hashing and role-based authorization.
- Administrator seeding through configuration.
- Protection against concurrent removal of the last administrator.
- Project and task management.
- Search, filtering, priorities, and pagination.
- Login rate limiting and configurable CORS.
- Database health checks and integration tests.

## Technology Stack

- C#, ASP.NET Core Minimal APIs, .NET 11
- Entity Framework Core, Npgsql, PostgreSQL
- React 19, TypeScript, Vite
- React Router, TanStack Query
- xUnit, Vitest
- Docker, GitHub Actions
- Render, Neon, Netlify

## .NET Support Policy

This project targets **.NET 11 (Standard Term Support)**.

.NET 11 was released in November 2026 and is supported until November 2028. The project should receive regular servicing updates.

Official support policy:  
https://learn.microsoft.com/en-us/dotnet/core/releases-and-support

## Recruiter Demo Access

Public user registration is available on the live application. Recruiters can create a standard user account directly.

Administrator access is not publicly exposed.

## Architecture

The application uses a separately deployed React frontend, ASP.NET Core API, and PostgreSQL database.

```mermaid
flowchart LR
    A[Browser] --> B[React + TypeScript]
    B -->|HTTPS| C[ASP.NET Core API]
    C --> D[Entity Framework Core]
    D --> E[(PostgreSQL)]

    B -. Hosted on .-> F[Netlify]
    C -. Hosted on .-> G[Render]
    E -. Hosted on .-> H[Neon]
```

- **Frontend:** React application hosted on Netlify.
- **Backend:** ASP.NET Core API hosted on Render.
- **Database:** PostgreSQL hosted on Neon.
- **Communication:** HTTPS requests between the frontend and API.

## Design Decisions and Tradeoffs

| Decision | Reason | Tradeoff |
|---|---|---|
| ASP.NET Core Minimal APIs | Lightweight endpoints and built-in dependency injection. | Requires deliberate organization as the application grows. |
| PostgreSQL with EF Core | Relational data integrity and maintainable database access. | Requires migration management and query-performance monitoring. |
| JWT authentication | Stateless authentication between frontend and API. | Token expiration and secure storage require careful handling. |
| Separate frontend and backend deployments | Independent builds and deployments. | Requires correct CORS and environment configuration. |
| Testcontainers | Integration tests against a real PostgreSQL database. | Tests require Docker and take longer than isolated unit tests. |
| Explicit production SQL migrations | Reviewed and controlled database schema changes. | Requires a deliberate migration step during deployment. |

## API Documentation

The OpenAPI specification is available at [`docs/openapi.json`](docs/openapi.json).

## Local Development

**Requirements:** .NET 11 SDK, Node.js, npm, and PostgreSQL.

Clone the repository:

```bash
git clone https://github.com/alikassem877/TaskTracker.git
cd TaskTracker
```

### Backend Configuration

Configure backend User Secrets:

- `ConnectionStrings:DefaultConnection`
- `Jwt:Key`
- `Jwt:Issuer`
- `Jwt:Audience`

Optional administrator seeding:

- `AdminSeed:Email`
- `AdminSeed:Password`

Use separate development credentials and a development database.

### Apply Database Migrations

```bash
dotnet ef database update --project ./TaskTracker.Core --startup-project ./TaskApi
```

### Run the API

```bash
dotnet run --project ./TaskApi
```

### Run the Frontend

```bash
cd tasktracker-client
npm install
npm run dev
```

Local frontend configuration in `.env.local`:

```text
VITE_API_URL=http://localhost:5205
```

## Production Environment Variables

**Backend:**

- `ASPNETCORE_ENVIRONMENT`
- `ConnectionStrings__DefaultConnection`
- `Jwt__Key`
- `Jwt__Issuer`
- `Jwt__Audience`
- `AdminSeed__Email`
- `AdminSeed__Password`
- `AllowedOrigins__0`

**Frontend:**

- `VITE_API_URL`

Configure values in the hosting platform. Never commit credentials.

## Database Migrations

Production migrations use an explicitly reviewed idempotent SQL script rather than running `Migrate()` on every application startup.

Script: `docs/migrations-idempotent.sql`

Generate or regenerate it from the repository root:

```bash
dotnet ef migrations script --idempotent --project ./TaskTracker.Core --startup-project ./TaskApi --output ./docs/migrations-idempotent.sql
```

Review the generated SQL before applying it to production.

## Testing

**Backend:**

```bash
dotnet test TaskManagement.slnx
```

**Frontend:**

```bash
cd tasktracker-client
npm test
npm run build
```

Backend integration tests use Testcontainers with PostgreSQL.

Performance benchmark results: `docs/performance-benchmark.md`.

## Deployment

| Component | Platform |
|---|---|
| Frontend | Netlify |
| API | Render |
| Database | Neon |
| API container | Docker |

The frontend is built from `tasktracker-client` and published from `dist`.

The API uses the repository Dockerfile. Netlify uses a fallback rewrite to `index.html` for client-side routes.

Free hosting plans have usage limits and may introduce cold starts or sleeping services.

## Security

- Separate development and production credentials.
- Password hashing and JWT authorization.
- Configured CORS origins instead of `AllowAnyOrigin`.
- Login rate limiting.
- Sensitive SQL logging restricted to development and testing.
- Production secrets configured through environment variables.

## Docker Image Optimization

Compared a single-stage Docker build with the multi-stage production build.

| Build | Image Content Size |
|---|---:|
| Single-stage baseline (.NET SDK) | 530 MB |
| Multi-stage production (.NET runtime) | 116 MB |

The multi-stage image is approximately **78.1% smaller**. The final image contains the published application and runtime without the .NET SDK or build tools.

## What I Would Improve Next

- CI-gated production deployments.
- More end-to-end frontend tests.
- Centralized production monitoring.
- Improved database migration automation.
- Additional collaboration features.
## Database Providers

- PostgreSQL is the default provider.
- SQL Server is supported through Entity Framework Core.
- Configure the provider using the `DatabaseProvider` setting (`PostgreSql` or `SqlServer`).
- PostgreSQL migrations are maintained in `TaskTracker.Core`.
- SQL Server migrations are maintained separately in `TaskTracker.SqlServerMigrations`.
