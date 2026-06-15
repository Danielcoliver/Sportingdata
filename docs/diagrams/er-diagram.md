# Diagrama entidade-relacionamento

```mermaid
erDiagram
    USERS {
        uuid Id PK
        string FullName
        string Email
        string PasswordHash
        string Role
    }

    TEAMS {
        uuid Id PK
        string Name
        string ShortCode
        string Country
        string CoachName
        string CrestUrl
        bool IsArchived
    }

    PLAYERS {
        uuid Id PK
        string FullName
        string Position
        int ShirtNumber
        date BirthDate
        uuid TeamId FK
        bool IsArchived
    }

    MATCHES {
        uuid Id PK
        uuid HomeTeamId FK
        uuid AwayTeamId FK
        datetime MatchDateUtc
        string Competition
        string Venue
        int HomeScore "nullable"
        int AwayScore "nullable"
        bool IsArchived
    }

    METRICS {
        uuid Id PK
        string Name
        decimal Value
        string Unit
        string Scope
        uuid PlayerId FK "nullable"
        uuid TeamId FK "nullable"
        uuid MatchId FK "nullable"
        datetime RecordedAtUtc
        bool IsArchived
    }

    EXTERNAL_IMPORT_SNAPSHOTS {
        uuid Id PK
        string CacheKey UK
        string Provider
        text PayloadJson
        datetime FetchedAtUtc
        datetime ExpiresAtUtc
    }

    TEAMS ||--o{ PLAYERS : contains
    TEAMS ||--o{ MATCHES : homeTeam
    TEAMS ||--o{ MATCHES : awayTeam
    PLAYERS ||--o{ METRICS : playerMetrics
    MATCHES ||--o{ METRICS : matchMetrics
    TEAMS ||--o{ METRICS : teamMetrics
```
