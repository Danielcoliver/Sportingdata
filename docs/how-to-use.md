# How to use sportingdata

## 1. Start the database
Run in the project root:

```bash
docker compose up -d
```

This starts PostgreSQL on port `5432`.

## 2. Configure the external API
Create the local environment file:

```powershell
Copy-Item .env.example .env
```

Edit `.env` and provide your `football-data.org` token:

```text
ExternalProvider__ApiToken=your_token_here
```

The file is loaded automatically and ignored by Git. Restart the API after changing it.

## 3. Run the API
Run:

```bash
dotnet tool restore
dotnet restore
dotnet run --project src/SportingData.Api
```

The backend applies pending EF Core migrations and, in `Development`, seeds the demonstration administrator.

## 4. Open the frontend
Open the root URL shown by ASP.NET Core in the browser, for example:

- `http://localhost:5000/`

The page includes:
- login form
- user registration form
- import buttons
- dashboard and data explorer
- management screens for teams, players, matches and metrics

## 5. Login
Use the seeded account:

- e-mail: `admin@sportingdata.local`
- password: `SportingData123!`

When `Keep this session in this browser` is checked, the backend issues a persistent `HttpOnly` cookie until the JWT expires. Otherwise, the browser receives a session cookie.

## 6. Import data
You have two options:

### Sample import
Click `Import sample data`.

Use this when you want predictable local data without relying on an external provider.

### Real import
Selecione a competicao, informe o ano inicial da temporada e clique em `Upload Real Data`.

This uses the official `football-data.org` v4 competition endpoints. The token and operational settings come from the root `.env` file and `src/SportingData.Api/appsettings.json`; competition and season come from the import screen.

Default configuration:
- provider: `FootballData`
- base URL: `https://api.football-data.org/v4/`
- competition code: `PL`
- season: `2025`
- window past: `90 days`
- window future: `90 days`
- max matches: `500`

The backend reads:
- competition teams
- coaches and squad members included in the teams response
- competition standings
- competition matches filtered by season and date range

This keeps the import compatible with the free plan and avoids day-by-day scraping loops.
The provider response is cached in PostgreSQL for 60 minutes. Clicking real import again during this period reuses the cache and does not consume additional API calls.
New external calls are spaced by at least seven seconds by default to respect a ten-calls-per-minute limit.
Transient HTTP failures are retried up to three times. Database changes are committed atomically, so an invalid payload does not leave a partial import.

Para trocar de liga, basta selecionar outra competicao e temporada na tela. Nao e necessario editar o `.env` nem reiniciar a API.

## 6. Query data
After importing or creating records, use the dashboard, explorer or management screens. The latest API response is shown in the runtime console.

## 7. Manage records
Administrators can create, edit and archive records in the management screens. Matches may omit both scores while they are scheduled.

This calls:

```text
POST /api/teams
```

## 8. Use Swagger
If you prefer testing the API directly, open:

- `http://localhost:5000/swagger`

Suggested flow in Swagger:
1. `POST /api/auth/login`
2. Keep the same browser tab open so the authentication cookie is available
3. Call protected endpoints

## 9. Run automated tests
Run:

```bash
dotnet test
```

## 10. Notes
- Public registration does not allow creating administrator accounts.
- Deletes are logical archives, preserving historical data.
- If the real provider is unavailable and fallback is enabled, sample data is used instead.
- The free plan of `football-data.org` allows `10 calls/minute` and provides delayed competition data.
- Import history is not persisted in this academic version.
- If a database was created by the older `EnsureCreated` version, recreate the local Docker volume before the first run with migrations.
