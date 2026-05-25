# Diagrama de sequencia - importacao

```mermaid
sequenceDiagram
    actor Analyst
    participant Api as SportingDataApi
    participant ImportService as ImportService
    participant ExternalSource as ExternalProvider
    participant Db as PostgreSQL

    Analyst->>Api: POST /api/imports/sample
    Api->>ImportService: ImportAsync()
    ImportService->>ExternalSource: FetchAsync()
    ExternalSource-->>ImportService: Teams, Players, Matches, Metrics
    ImportService->>ImportService: Validate payload and remove duplicates
    ImportService->>Db: Save teams and players
    ImportService->>Db: Save matches
    ImportService->>Db: Save metrics
    Db-->>ImportService: Persisted successfully
    ImportService-->>Api: ImportSummaryResponse
    Api-->>Analyst: 200 OK
```
