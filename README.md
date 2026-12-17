# TaskTracker

[![CI](https://github.com/alikassem877/TaskTracker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/alikassem877/TaskTracker/actions/workflows/ci.yml)

A full-stack task management application built with ASP.NET Core, React, TypeScript, and PostgreSQL.

## Live Demo

- **Frontend:** https://tasktracker71.netlify.app
- **Backend API:** https://tasktracker-api-botc.onrender.com
- **Health Check:** https://tasktracker-api-botc.onrender.com/health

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
- Docker, Render, Neon, Netlify

## .NET Support Policy

This project targets **.NET 11 (Standard Term Support)**.

.NET 11 was released in November 2026 and is supported until November 2028. The project should receive regular servicing updates.

Official support policy:  
https://learn.microsoft.com/en-us/dotnet/core/releases-and-support

## Recruiter Demo Access

Public user registration is available on the live application. Recruiters can create a standard user account directly. Administrator access is not publicly exposed.

## Architecture

The React frontend is hosted on Netlify and communicates with the ASP.NET Core API on Render over HTTPS. The API uses Entity Framework Core and Npgsql to access PostgreSQL hosted on Neon.

**Architecture flow:**

Browser → React/TypeScript (Netlify) → ASP.NET Core API (Render) → Entity Framework Core → PostgreSQL (Neon).

## API Documentation

The OpenAPI specification is available at [`docs/openapi.json`](docs/openapi.json).

## Local Development

**Requirements:** .NET 11 SDK, Node.js, npm, and PostgreSQL.

Clone the repository:

```bash
git clone https://github.com/alikassem877/TaskTracker.git
cd TaskTracker
```

Configure backend User Secrets:

- `ConnectionStrings:DefaultConnection`
- `Jwt:Key`
- `Jwt:Issuer`
- `Jwt:Audience`

Optional administrator seeding:

- `AdminSeed:Email`
- `AdminSeed:Password`

Use separate development credentials and a development database.

Apply migrations:

```bash
dotnet ef database update --project ./TaskTracker.Core --startup-project ./TaskApi
```

Run the API:

```bash
dotnet run --project ./TaskApi
```

Run the frontend:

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

Production migrations use an explicitly reviewed idempotent SQL script rather than running `Migrate()` on every startup.

Script: `docs/migrations-idempotent.sql`

Generate or regenerate it from the repository root:

```bash
dotnet ef migrations script --idempotent \
  --project ./TaskTracker.Core \
  --startup-project ./TaskApi \
  --output ./docs/migrations-idempotent.sql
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

Performance benchmark results: `docs/performance-benchmark.md`.

## Deployment

| Component | Platform |
|---|---|
| Frontend | Netlify |
| API | Render |
| Database | Neon |
| API container | Docker |

The frontend is built from `tasktracker-client` and published from `dist`. The API uses the repository Dockerfile. Netlify uses a fallback rewrite to `index.html` for client-side routes.

Free hosting plans have usage limits and may introduce cold starts or sleeping services.

## Security

- Separate development and production credentials.
- Password hashing and JWT authorization.
- Configured CORS origins, not `AllowAnyOrigin`.
- Login rate limiting.
- Sensitive SQL logging restricted to development and testing.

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
