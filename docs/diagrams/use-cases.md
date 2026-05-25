# Diagrama de casos de uso

```mermaid
flowchart LR
    Analyst[Analyst]
    Coach[Coach]
    Director[Director]
    Admin[Administrator]

    Login[Login]
    ManageTeams[ManageTeams]
    ManagePlayers[ManagePlayers]
    ManageMatches[ManageMatches]
    ManageMetrics[ManageMetrics]
    FilterData[FilterData]
    ImportData[ImportExternalData]
    ViewHistory[ViewHistoricalData]

    Analyst --> Login
    Coach --> Login
    Director --> Login
    Admin --> Login

    Analyst --> ManageTeams
    Analyst --> ManagePlayers
    Analyst --> ManageMatches
    Analyst --> ManageMetrics
    Analyst --> FilterData
    Analyst --> ImportData
    Analyst --> ViewHistory

    Coach --> FilterData
    Coach --> ViewHistory
    Director --> FilterData
    Director --> ViewHistory

    Admin --> ManageTeams
    Admin --> ManagePlayers
    Admin --> ManageMatches
    Admin --> ManageMetrics
    Admin --> ImportData
```
