# sportingdata

`sportingdata` is a sports analytics backend built for an academic final project. The system centralizes teams, players, matches and performance metrics, offering secure authentication, complete CRUD APIs, Swagger documentation, automated tests, PostgreSQL persistence with Docker and a simple browser frontend for login and API consumption.

## Project goals
- Replace spreadsheet-driven tracking with a structured API.
- Preserve historical sports data.
- Support performance analysis with filters by team, player and date.
- Provide a secure backend ready to serve a login frontend.

## Tech stack
- `C# / .NET 8`
- `ASP.NET Core Web API`
- `Entity Framework Core`
- `PostgreSQL`
- `Docker Compose`
- `JWT Authentication`
- `Swagger / OpenAPI`
- `xUnit`

## Architecture
The solution follows a clean architecture-inspired structure:

- `src/SportingData.Api`: controllers, middleware, Swagger and authentication setup.
- `src/SportingData.Application`: use cases, DTOs, validations and service contracts.
- `src/SportingData.Domain`: entities and enums.
- `src/SportingData.Infrastructure`: EF Core, repositories, JWT and import services.
- `tests/SportingData.Api.Tests`: automated tests.
- `docs`: BRD, SRS, planning and diagrams.

## Main features
- Secure login with hashed passwords and JWT tokens.
- CRUD for `teams`, `players`, `matches` and `metrics`.
- Match filtering by team and date.
- Metrics filtering by player, team, match and metric name.
- Import endpoint for external sports data with sample payload fallback.
- Real match import using the official `football-data.org` competition endpoints.
- Soft-delete style archival to preserve historical data.
- Global exception handling with standardized JSON errors.
- Swagger documentation with Bearer authentication support.
- Simple frontend at `/` for login, import and quick API actions.

## Running the project
### 1. Start PostgreSQL
```bash
docker compose up -d
```

### 2. Run the API
```bash
dotnet restore
dotnet run --project src/SportingData.Api
```

### 3. Open Swagger
Access:

- `https://localhost:5001/swagger`
- or the local URL printed by ASP.NET Core

### 4. Open the frontend
Access the application root in the browser:

- `https://localhost:5001/`
- or the local URL printed by ASP.NET Core

## Default configuration
The default connection string is stored in `src/SportingData.Api/appsettings.json` and points to:

- host: `localhost`
- port: `5432`
- database: `sportingdata`
- user: `postgres`
- password: `postgres`

## Seeded administrator
At startup, the API seeds an administrator account if the database is empty:

- e-mail: `admin@sportingdata.local`
- password: `SportingData123!`

You can also register additional users with `POST /api/auth/register`.
Self-registration does not allow creating new `Administrator` accounts.

## Important endpoints
- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET|POST|PUT|DELETE /api/teams`
- `GET|POST|PUT|DELETE /api/players`
- `GET|POST|PUT|DELETE /api/matches`
- `GET|POST|PUT|DELETE /api/metrics`
- `POST /api/imports/sample`
- `POST /api/imports/real`

## Real football import
The real import mode now uses the official `football-data.org` v4 competition endpoints. It is configured in `src/SportingData.Api/appsettings.json`.

Important fields:
- `ExternalProvider.Provider`
- `ExternalProvider.BaseUrl`
- `ExternalProvider.ApiToken`
- `ExternalProvider.CompetitionCode`
- `ExternalProvider.Season`
- `ExternalProvider.WindowPastDays`
- `ExternalProvider.WindowFutureDays`
- `ExternalProvider.MaxMatches`

Example:

```json
"ExternalProvider": {
  "FallbackToSampleDataOnError": false,
  "Provider": "FootballData",
  "BaseUrl": "https://api.football-data.org/v4/",
  "ApiToken": "YOUR_TOKEN_HERE",
  "CompetitionCode": "PL",
  "Season": 2025,
  "LeagueName": "Premier League",
  "WindowPastDays": 90,
  "WindowFutureDays": 90,
  "MaxMatches": 500
}
```

With this setup, the backend calls the documented competition subresources for teams, standings and matches, using the configured season plus the requested date window.

If the provider fails and `FallbackToSampleDataOnError` is `true`, the backend falls back to the internal sample dataset.

## Frontend usage
The browser frontend lets you:
- log in with the seeded administrator
- register non-admin users
- import sample or real sports data
- list teams, players, matches and metrics
- create a new team through the API

See the step-by-step guide in `docs/how-to-use.md`.

## Automated tests
Run:

```bash
dotnet test
```

The test suite covers at least 5 automated cases, including:
- password hashing on registration
- login rejection for invalid password
- team creation
- duplicate match prevention
- metrics filtering by team

## Academic artifacts
- `docs/BRD.md`
- `docs/SRS.md`
- `docs/planning.md`
- `docs/how-to-use.md`
- `docs/diagrams/use-cases.md`
- `docs/diagrams/class-diagram.md`
- `docs/diagrams/er-diagram.md`
- `docs/diagrams/sequence-import.md`

## Notes
- Historical records are preserved via archival instead of hard deletion.
- The free `football-data.org` tier is limited to `10 calls/minute` and delayed competition data.
