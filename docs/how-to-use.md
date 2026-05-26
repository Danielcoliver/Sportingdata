# How to use sportingdata

## 1. Start the database
Run in the project root:

```bash
docker compose up -d
```

This starts PostgreSQL on port `5432`.

## 2. Run the API
Run:

```bash
dotnet restore
dotnet run --project src/SportingData.Api
```

The backend starts, creates the database schema if needed and seeds the administrator user.

## 3. Open the frontend
Open the root URL shown by ASP.NET Core in the browser, for example:

- `https://localhost:5001/`

The page includes:
- login form
- user registration form
- import buttons
- quick data loading buttons
- team creation form

## 4. Login
Use the seeded account:

- e-mail: `admin@sportingdata.local`
- password: `SportingData123!`

After login, the page stores the JWT in browser local storage and uses it on authenticated requests.

## 5. Import data
You have two options:

### Sample import
Click `Import sample data`.

Use this when you want predictable local data without relying on an external provider.

### Real import
Click `Import real sports data`.

This uses the official `football-data.org` v4 competition endpoints according to the configuration in `src/SportingData.Api/appsettings.json`.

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
- competition standings
- competition matches filtered by season and date range

This keeps the import compatible with the free plan and avoids day-by-day scraping loops.

If you want another supported competition, change `CompetitionCode`, keep a valid `Season`, restart the API and run the import again.

## 6. Query data
After importing or creating records, use:
- `Load teams`
- `Load players`
- `Load matches`
- `Load metrics`

The response body is shown in the result panel.

## 7. Create a team manually
Fill the `Create team` form and click `Create team`.

This calls:

```text
POST /api/teams
```

## 8. Use Swagger
If you prefer testing the API directly, open:

- `https://localhost:5001/swagger`

Suggested flow in Swagger:
1. `POST /api/auth/login`
2. Copy the JWT token
3. Click `Authorize`
4. Call protected endpoints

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
