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
        int HomeScore
        int AwayScore
        bool IsArchived
    }

    METRICS {
        uuid Id PK
        string Name
        decimal Value
        string Unit
        string Scope
        uuid PlayerId FK
        uuid TeamId FK
        uuid MatchId FK
        datetime RecordedAtUtc
        bool IsArchived
    }

    TEAMS ||--o{ PLAYERS : contains
    TEAMS ||--o{ MATCHES : homeTeam
    TEAMS ||--o{ MATCHES : awayTeam
    PLAYERS ||--o{ METRICS : playerMetrics
    MATCHES ||--o{ METRICS : matchMetrics
    TEAMS ||--o{ METRICS : teamMetrics
```
