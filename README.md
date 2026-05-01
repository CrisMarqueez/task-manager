# TaskManager (.NET + SQLite ADO.NET + React)

Technical interview exercise built with **.NET C#**, **Clean Architecture**, **TDD**, **SQLite via ADO.NET** (no Entity Framework / Dapper / MediatR), a REST API with **JWT authentication**, and a **React** frontend implementing CRUD.

## Requirements
- **.NET SDK**: projects target `net8.0` (the repo includes a `global.json` pinned to the SDK available on this machine).
- **Node.js**: recommended **>= 18** for the frontend.

## Run (Backend / API)
From the repository root:

```bash
cd TaskManager
dotnet build
dotnet run --project .\src\TaskManager.Api\TaskManager.Api.csproj
```

- **Swagger**: `http://localhost:5116/swagger`
- The SQLite database file (`taskmanager.db`) is created in the API working directory.

### Seeded demo credentials
- **Email**: `demo@demo.com`
- **Password**: `Demo123!`

## Run (Frontend)

```bash
cd TaskManager\frontend
npm install
npm run dev
```

By default, the frontend calls the API at `http://localhost:5116`.

### Configure API URL (optional)
Create a `.env` file in `frontend/`:

```bash
VITE_API_BASE_URL=http://localhost:5116
```

## Main endpoints
- **Public**: `GET /api/public/ping`
- **Auth**:
  - `POST /api/auth/register`
  - `POST /api/auth/login`
  - `GET /api/auth/me` (authorized)
- **Tasks (authorized)**:
  - `GET /api/tasks`
  - `GET /api/tasks/{id}`
  - `POST /api/tasks`
  - `PUT /api/tasks/{id}`
  - `DELETE /api/tasks/{id}`

## Tests

```bash
cd TaskManager
dotnet test
```

## Clean Architecture (quick map)
- `src/TaskManager.Domain`: entities and core types.
- `src/TaskManager.Application`: use cases + interfaces (framework-independent rules).
- `src/TaskManager.Infrastructure`: SQLite (ADO.NET), PBKDF2 password hashing, JWT token issuing.
- `src/TaskManager.Api`: controllers and HTTP pipeline.

## “GenAI tools” section
See: [`docs/GenAI.md`](docs/GenAI.md)

