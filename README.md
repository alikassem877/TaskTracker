# TaskTracker

A full-stack task management application built with **ASP.NET Core, React, TypeScript, and PostgreSQL**. Users can register, log in, and manage their own tasks through a protected interface.

## Features

### Backend
- User registration and JWT authentication
- Secure password hashing
- User-specific task ownership
- Create, complete, reopen, and delete tasks
- Pagination, filtering, and search
- Login rate limiting
- Input validation and consistent API error handling
- Health checks and CORS configuration
- PostgreSQL indexing for common task queries

### Frontend
- React with TypeScript
- Protected and guest routes
- Login and registration
- Task creation and management
- Task filtering and pagination
- TanStack Query for server-state management
- Optimistic updates with rollback on failure
- API error handling and automatic logout on HTTP 401
- Form validation with Zod

## Technology Stack

| Area | Technologies |
|---|---|
| Backend | C#, ASP.NET Core Minimal APIs |
| Database | PostgreSQL, Entity Framework Core |
| Authentication | JWT |
| Frontend | React, TypeScript, Vite |
| Server State | TanStack Query |
| Validation | Zod |
| Testing | xUnit, Vitest |
| Version Control | Git, GitHub |

## Project Structure

```text
TaskTracker/
├── TaskApi/
├── TaskTracker.Core/
├── TaskApi.Tests/
├── tasktracker-client/
│   ├── src/
│   ├── package.json
│   └── ...
├── docs/
│   └── performance-benchmark.md
├── TaskManagement.slnx
└── README.md
```

## Getting Started

### Prerequisites

- .NET SDK 11
- PostgreSQL
- Node.js and npm

### 1. Clone the repository

```bash
git clone https://github.com/alikassem877/TaskTracker.git
cd TaskTracker
```

### 2. Configure the backend

Initialize User Secrets:

```bash
dotnet user-secrets init --project ./TaskApi

### 3. Run the API

```bash
dotnet run --project TaskApi
```

The API runs at:

```text
http://localhost:5205
```

### 4. Configure and run the frontend

Open another terminal:

```bash
cd tasktracker-client
npm install
```

Create a `.env.local` file inside `tasktracker-client`:

```env
VITE_API_URL=http://localhost:5205
```

Start the development server:

```bash
npm run dev
```

The frontend runs at:

```text
http://localhost:5173
```

## Testing

### Backend tests

From the repository root:

```bash
dotnet test TaskManagement.slnx
```

### Frontend tests

From `tasktracker-client`:

```bash
npm test
```

### Frontend production build

```bash
npm run build
```

## PostgreSQL Performance Benchmark

The project includes a benchmark documenting the effect of a composite index on `(UserId, IsDone)`.

The recorded execution-plan change was:

**Sequential Scan → Bitmap Index Scan → Bitmap Heap Scan**

The benchmark includes the before-and-after execution plans and measurements using `EXPLAIN ANALYZE` and `BUFFERS`.

See [docs/performance-benchmark.md](docs/performance-benchmark.md) for the methodology and results.

## License

This project is available as an open-source repository on GitHub.