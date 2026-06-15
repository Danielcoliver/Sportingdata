# Diagrama de classes

```mermaid
classDiagram
    class User {
        +Guid Id
        +string FullName
        +string Email
        +string PasswordHash
        +UserRole Role
    }

    class Team {
        +Guid Id
        +string Name
        +string ShortCode
        +string Country
        +string CoachName
        +string CrestUrl
    }

    class Player {
        +Guid Id
        +string FullName
        +string Position
        +int ShirtNumber
        +DateOnly BirthDate
        +Guid TeamId
    }

    class Match {
        +Guid Id
        +Guid HomeTeamId
        +Guid AwayTeamId
        +DateTime MatchDateUtc
        +string Competition
        +string Venue
        +int? HomeScore
        +int? AwayScore
    }

    class Metric {
        +Guid Id
        +string Name
        +decimal Value
        +string Unit
        +MetricScope Scope
        +Guid? PlayerId
        +Guid? TeamId
        +Guid? MatchId
    }

    class ExternalImportSnapshot {
        +Guid Id
        +string CacheKey
        +string Provider
        +string PayloadJson
        +DateTime FetchedAtUtc
        +DateTime ExpiresAtUtc
    }

    Team "1" --> "*" Player : has
    Team "1" --> "*" Match : home
    Team "1" --> "*" Match : away
    Player "1" --> "*" Metric : owns
    Match "1" --> "*" Metric : registers
```
