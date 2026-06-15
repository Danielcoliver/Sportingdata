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
- Login with hashed passwords, JWT tokens and role-based authorization.
- CRUD for `teams`, `players`, `matches` and `metrics`.
- Match filtering by team and date.
- Metrics filtering by player, team, match and metric name.
- Atomic import endpoint for external sports data with validation and sample payload fallback.
- Real match import using the official `football-data.org` competition endpoints.
- Coach and squad import from the competition teams response.
- PostgreSQL snapshot cache to avoid spending external API quota on repeated imports.
- Short retry with backoff for transient external API failures.
- Soft-delete style archival to preserve historical data.
- EF Core migrations and database constraints for core consistency rules.
- Global exception handling with standardized JSON errors.
- Swagger documentation with Bearer authentication support.
- Simple frontend at `/` for login, import and quick API actions.

## Running the project
### 1. Start PostgreSQL
```bash
docker compose up -d
```

### 2. Restore tools and packages
```bash
dotnet tool restore
dotnet restore
```

### 3. Configure the local environment
Copy the example file:

```powershell
Copy-Item .env.example .env
```

Open `.env` and set your `football-data.org` token:

```text
ExternalProvider__ApiToken=your_token_here
```

The API loads the closest `.env` file automatically. Variables already defined in the operating system take precedence.
The local `.env` file is ignored by Git and must not be committed.

### 4. Run the API
```bash
dotnet run --project src/SportingData.Api
```

The API applies pending EF Core migrations during startup.

### 5. Open Swagger
Access:

- `http://localhost:5000/swagger`
- or the local URL printed by ASP.NET Core

### 6. Open the frontend
Access the application root in the browser:

- `http://localhost:5000/`
- or the local URL printed by ASP.NET Core

## Default configuration
The default connection string is stored in `src/SportingData.Api/appsettings.json` and points to:

- host: `localhost`
- port: `5432`
- database: `sportingdata`
- user: `postgres`
- password: `postgres`

## Development administrator
The `Development` profile seeds a local demonstration administrator when the database is empty:

- e-mail: `admin@sportingdata.local`
- password: `SportingData123!`

You can also register additional users with `POST /api/auth/register`.
Self-registration does not allow creating new `Administrator` accounts.

The demo administrator and demo JWT key are defined only in `appsettings.Development.json`. Outside development, configure at least:

```text
Jwt__SecretKey=<a key with at least 32 bytes>
ConnectionStrings__DefaultConnection=<database connection>
```

The demo administrator remains disabled unless `DemoAdministrator__Enabled=true` is explicitly configured.

## Important endpoints
- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET|POST|PUT|DELETE /api/teams`
- `GET|POST|PUT|DELETE /api/players`
- `GET|POST|PUT|DELETE /api/matches`
- `GET|POST|PUT|DELETE /api/metrics`
- `POST /api/imports/sample`
- `POST /api/imports/real`
- `POST /api/imports/metrics`

## Real football import
The real import mode uses the official `football-data.org` v4 competition endpoints. Non-sensitive defaults remain in `src/SportingData.Api/appsettings.json`; the API token belongs in the root `.env` file.

Important fields:
- `ExternalProvider.Provider`
- `ExternalProvider.BaseUrl`
- `ExternalProvider.ApiToken`
- `ExternalProvider.WindowPastDays`
- `ExternalProvider.WindowFutureDays`
- `ExternalProvider.MaxMatches`

Example `.env` configuration:

```text
ExternalProvider__Provider=FootballData
ExternalProvider__BaseUrl=https://api.football-data.org/v4/
ExternalProvider__ApiToken=your_token_here
ExternalProvider__WindowPastDays=90
ExternalProvider__WindowFutureDays=90
ExternalProvider__MaxMatches=500
ExternalProvider__FallbackToSampleDataOnError=false
ExternalProvider__CacheDurationMinutes=60
ExternalProvider__MinimumRequestIntervalSeconds=7
```

Liga e temporada nao pertencem ao `.env`: o administrador escolhe ambas na tela de importacao. A API tambem expoe `GET /api/imports/competitions` e recebe a selecao em `POST /api/imports/real?competitionCode=PL&season=2025`.

With this setup, the backend calls the documented competition subresources for teams, standings and matches, using the selected season plus the configured date window.
The teams response is also used to import `coach`, `squad` and `staff` data without one additional request per team.

If the provider fails and `FallbackToSampleDataOnError` is `true`, the backend falls back to the internal sample dataset.
Transient HTTP errors are retried up to three times with a short exponential backoff.
External requests are serialized and separated by at least seven seconds by default, keeping the application below a limit of ten calls per minute.

Successful provider payloads are stored in the `external_import_snapshots` PostgreSQL table. Repeated imports reuse the snapshot for 60 minutes by default and therefore make no external HTTP calls. The imported teams, players, matches and metrics continue to be stored in their normal PostgreSQL tables.
The import response includes `coachesFound`, which counts distinct valid coach names supplied by the provider. Coaches remain stored as `Team.CoachName`, not as a separate table.

Get a token from `football-data.org`, place it only in `.env`, restart the API and use `Upload Real Data`.

### Optional SofaScore player enrichment

RapidAPI SofaScore can enrich imported players with nationality, height, preferred foot and the provider player ID. FootballData remains the primary competition provider.

Use the structured environment variables below:

```text
RapidApi__Enabled=true
RapidApi__ApiKey=your_rapidapi_key_here
RapidApi__Host=sofascore.p.rapidapi.com
RapidApi__BaseUrl=https://sofascore.p.rapidapi.com/
RapidApi__CacheDurationMinutes=1440
RapidApi__MinimumRequestIntervalSeconds=13
RapidApi__MaxTeamsPerImport=50
RapidApi__MetricsEnabled=true
RapidApi__MaxMetricRequestsPerRun=30
RapidApi__MaxMatchesPerMetricSync=10
RapidApi__CompletedMatchCacheDurationMinutes=525600
```

For compatibility, the application also reads a root variable named `Rapidapi`, but `RapidApi__ApiKey` is preferred. The key is sent only by the backend. Team search and squad responses are cached in PostgreSQL, and ambiguous player matches are skipped instead of guessed.

The import screen also provides a manual SofaScore metric sync for one selected team. It imports season totals for players and teams plus player/team statistics for up to ten recent completed matches. The UI shows the maximum request cost before starting. Requests are serialized with a 13-second interval, capped per run and cached in PostgreSQL; completed match responses are retained for one year by default.

## Frontend usage
The browser frontend lets you:
- log in with the seeded administrator
- register non-admin users
- import sample or real sports data
- simulate the 2026 World Cup official knockout bracket, including the 495 third-place combinations
- simulate the Champions League knockout path from the fixtures published by the provider
- list teams, players, matches and metrics
- create a new team through the API

Tournament data is available to administrators through `GET /api/tournaments/{competitionCode}?season={season}`. WC and CL responses reuse the PostgreSQL provider cache; simulation choices stay only in the browser and do not alter imported records.

See the step-by-step guide in `docs/how-to-use.md`.

## Automated tests
Run:

```bash
dotnet test
```

The test suite covers 41 automated cases, including:
- password hashing on registration
- correct `401` and `403` responses
- duplicate team name and short-code validation
- duplicate match prevention
- scheduled matches without a fake score
- metric scope consistency
- import upsert and archival behavior
- `.env` loading and environment-variable precedence
- PostgreSQL provider cache plus coach and squad mapping
- World Cup fixtures with teams that are still undecided
- all 495 FIFA World Cup third-place combinations
- tournament stage, standings and cache mapping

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
- Archived records do not block reuse of unique team, user and match identifiers.
- The free `football-data.org` tier is limited to `10 calls/minute` and delayed competition data.
- This is an academic local application, not a production deployment.
- JWTs may be stored in browser storage for the demonstration UI; do not reuse this session design for a public production system.
- Imports are manual and the application does not persist import history or run a background scheduler.
- Comparison screens between athletes or teams remain outside this delivery.

## Migrating from the previous local schema
Older revisions used `EnsureCreated` and did not have migration history. If you already ran that revision locally and do not need its demonstration data, recreate only the local Docker volume once:

```bash
docker compose down -v
docker compose up -d
```

This command deletes the local `sportingdata` database volume. It is not needed on a fresh clone.
