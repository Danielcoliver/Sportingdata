# Mapa de arquivos do SportingData

Este documento explica a estrutura do projeto e o papel de cada arquivo versionado. A ideia nao e substituir o codigo, mas dar um mapa rapido para quem precisa defender, manter ou evoluir o trabalho.

## Estado do Git

No momento da criacao deste documento, o repositario local estava sincronizado com o remoto:

- branch local: `main`
- remoto: `origin/main`
- commit atual: `6850122 feat: improve imports metrics and simulator`
- relacao: `HEAD`, `main` e `origin/main` apontavam para o mesmo commit

Isso significa que o push que antes estava pendente foi concluido.

## Visao geral

O projeto e um sistema web academico para consultar, importar e simular dados de futebol.

Ele usa uma arquitetura em camadas:

- `SportingData.Api`: entrada HTTP, autenticacao, Swagger, middleware e frontend estatico.
- `SportingData.Application`: regras de aplicacao, DTOs, contratos e casos de uso.
- `SportingData.Domain`: entidades centrais e enums.
- `SportingData.Infrastructure`: banco PostgreSQL, EF Core, repositorios e integracoes externas.
- `tests`: testes automatizados de servicos, importacao, metricas e configuracao.
- `docs`: documentacao academica e tecnica.

Fluxo simplificado:

```text
Browser / Swagger
  -> Controllers da API
  -> Services da Application
  -> Repositories / External Services da Infrastructure
  -> PostgreSQL e APIs externas
```

## Fluxos principais

### Autenticacao

1. O frontend chama `POST /api/auth/login` ou `POST /api/auth/register`.
2. `AuthController` repassa a requisicao para `AuthService`.
3. `AuthService` valida usuario, senha, papel e gera resposta.
4. `PasswordService` faz hash/verificacao da senha.
5. `JwtTokenService` gera o JWT.
6. O frontend guarda o token localmente para chamadas autenticadas.

Arquivos principais:

- `src/SportingData.Api/Controllers/AuthController.cs`
- `src/SportingData.Application/Services/AuthService.cs`
- `src/SportingData.Infrastructure/Services/SecurityAndImportServices.cs`
- `src/SportingData.Api/Security/AppAuthorization.cs`

### CRUD de equipes, jogadores, partidas e metricas

1. O controller recebe a chamada em `/api/teams`, `/api/players`, `/api/matches` ou `/api/metrics`.
2. A camada Application valida regras de negocio.
3. A Infrastructure busca ou salva dados via EF Core.
4. O `SportingDataDbContext` aplica filtros de arquivamento, indices e constraints.

Regras importantes:

- exclusao e feita por arquivamento (`IsArchived`), nao por remocao fisica;
- partida pode nao ter placar, mas se tiver placar precisa ter gols dos dois lados;
- metrica precisa apontar para a referencia correta conforme o escopo;
- equipe usa `Name` e `ShortCode` unicos apenas entre registros ativos.

### Importacao externa

1. O administrador escolhe competicao e temporada na tela de importacao.
2. A API chama `POST /api/imports/real?competitionCode=...&season=...`.
3. `ImportService` orquestra a persistencia.
4. `ExternalSportsDataService` consulta `football-data.org` ou reutiliza cache PostgreSQL.
5. Times, jogadores, partidas e metricas sao importados de forma transacional.
6. Siglas duplicadas de providers externos sao desambiguadas por `TeamCodeUtility`.

Esse ponto e importante: `FCB` pode significar Barcelona ou Bayern na API externa. Por isso o sistema nao deve usar a sigla como identidade global.

### SofaScore / RapidAPI

O projeto usa RapidAPI SofaScore como enriquecimento opcional:

- perfis de jogadores: nacionalidade, altura, pe preferido e ID SofaScore;
- metricas por equipe e por jogador;
- metricas gerais e por partidas recentes.

Para respeitar o limite da API, as chamadas sao serializadas, limitadas e cacheadas.

Arquivos principais:

- `src/SportingData.Infrastructure/Services/SofaScorePlayerEnrichmentService.cs`
- `src/SportingData.Infrastructure/Services/SofaScoreMetricDataService.cs`
- `src/SportingData.Infrastructure/Services/SofaScoreRequestLimiter.cs`
- `src/SportingData.Application/Services/MetricSyncService.cs`

### Simulador de torneios

O simulador fica no frontend estatico e usa o endpoint:

```text
GET /api/tournaments/{competitionCode}?season={season}
```

Ele suporta:

- Copa do Mundo (`WC`) com grupos, melhores terceiros e chave oficial;
- Champions League (`CL`) com classificacao da fase de liga e mata-mata.

As escolhas do simulador ficam no navegador e nao alteram os registros importados no banco.

## Arquivos da raiz

| Arquivo | Funcao |
| --- | --- |
| `.config/dotnet-tools.json` | Declara ferramentas locais do .NET restauradas com `dotnet tool restore`. |
| `.env.example` | Modelo seguro de variaveis de ambiente. Nao contem chave real. |
| `.gitignore` | Impede versionamento de arquivos locais como `.env`, `bin`, `obj` e artefatos temporarios. |
| `Directory.Build.props` | Configuracoes comuns de build para os projetos .NET. |
| `docker-compose.yml` | Sobe o PostgreSQL local usado pela API. |
| `Projeto Final.pdf` | Artefato academico final em PDF. |
| `README.md` | Guia principal de execucao, configuracao e endpoints. |
| `sportingdata.sln` | Solution .NET que agrupa API, Application, Domain, Infrastructure e testes. |

Observacao: o arquivo `.env` real existe localmente, mas e ignorado pelo Git. Ele deve guardar tokens e chaves reais.

## Pasta `docs`

| Arquivo | Funcao |
| --- | --- |
| `docs/BRD.md` | Documento de requisitos de negocio. Explica objetivo, valor e contexto do sistema. |
| `docs/SRS.md` | Especificacao de requisitos de software. Detalha requisitos funcionais e nao funcionais. |
| `docs/planning.md` | Planejamento do projeto, etapas e organizacao academica. |
| `docs/how-to-use.md` | Guia pratico de uso da aplicacao. |
| `docs/project-file-map.md` | Este documento. Explica os arquivos e como o projeto funciona. |
| `docs/diagrams/use-cases.md` | Diagrama/descricao de casos de uso. |
| `docs/diagrams/class-diagram.md` | Diagrama de classes do dominio. |
| `docs/diagrams/er-diagram.md` | Diagrama entidade-relacionamento do banco. |
| `docs/diagrams/sequence-import.md` | Sequencia do fluxo de importacao externa. |

## Projeto `SportingData.Api`

Camada de entrada do sistema. Ela configura HTTP, autenticacao, autorizacao, Swagger, arquivos estaticos e controllers.

| Arquivo | Funcao |
| --- | --- |
| `src/SportingData.Api/SportingData.Api.csproj` | Projeto ASP.NET Core Web API. Define dependencias e build da API. |
| `src/SportingData.Api/Program.cs` | Bootstrap da aplicacao. Carrega `.env`, registra camadas, configura JWT, Swagger, middleware, static files, migrations e seed. |
| `src/SportingData.Api/appsettings.json` | Configuracoes padrao: connection string local, JWT, provider externo e RapidAPI sem segredos reais. |
| `src/SportingData.Api/appsettings.Development.json` | Configuracoes de desenvolvimento, incluindo administrador demonstrativo local. |
| `src/SportingData.Api/Properties/launchSettings.json` | Perfis locais de execucao do ASP.NET Core. |
| `src/SportingData.Api/Configuration/DotEnvLoader.cs` | Carrega o arquivo `.env` mais proximo antes da aplicacao montar a configuracao. |
| `src/SportingData.Api/Security/AppAuthorization.cs` | Centraliza nomes de roles e policies: usuario autenticado e administrador. |
| `src/SportingData.Api/Middleware/ExceptionHandlingMiddleware.cs` | Converte excecoes da aplicacao em respostas JSON padronizadas. |
| `src/SportingData.Api/Controllers/AuthController.cs` | Rotas de registro e login. |
| `src/SportingData.Api/Controllers/EntityControllers.cs` | Controllers de equipes, jogadores, partidas, metricas, importacao e torneios. |

### Frontend estatico

| Arquivo | Funcao |
| --- | --- |
| `src/SportingData.Api/wwwroot/index.html` | Estrutura da interface: login, dashboard, explorador, gestao, importacao, metricas e simulador. |
| `src/SportingData.Api/wwwroot/styles.css` | Estilos visuais: layout clean, cards, tabelas, botoes, simulador, responsividade e estados. |
| `src/SportingData.Api/wwwroot/app.js` | Logica do frontend: login, chamadas API, filtros, CRUD, importacao, metricas, pagina de equipe e simulador. |

Partes importantes do `app.js`:

- `ROLE`, `ENTITY_CONFIG`, `ROUTES`: configuram papeis, formularios e telas.
- `state` e `refs`: guardam estado da UI e referencias DOM.
- `apiRequest`: centraliza chamadas HTTP com JWT.
- `setup*`: registra eventos de tela.
- `render*`: monta HTML dinamico.
- funcoes do simulador: montam Copa do Mundo, Champions League, classificacoes e mata-mata.

## Projeto `SportingData.Application`

Camada de casos de uso. Ela nao sabe detalhes de HTTP nem de banco; trabalha com contratos e regras.

| Arquivo | Funcao |
| --- | --- |
| `src/SportingData.Application/SportingData.Application.csproj` | Projeto da camada de aplicacao. |
| `src/SportingData.Application/DependencyInjection.cs` | Registra services da Application no container de DI. |
| `src/SportingData.Application/Abstractions/Interfaces.cs` | Contratos de repositorios, unidade de trabalho, providers externos e services. |
| `src/SportingData.Application/Common/ApplicationExceptions.cs` | Excecoes de negocio: not found, conflict, forbidden, unauthorized, bad request e erro externo. |
| `src/SportingData.Application/Common/ImportCompetitionCatalog.cs` | Lista as competicoes disponiveis para importacao. |
| `src/SportingData.Application/Common/TeamCodeUtility.cs` | Normaliza e gera siglas unicas para evitar colisoes como Bayern/Barcelona. |
| `src/SportingData.Application/Common/WorldCupThirdPlaceMatrix.cs` | API para resolver combinacoes de melhores terceiros da Copa. |
| `src/SportingData.Application/Common/WorldCupThirdPlaceMatrix.Generated.cs` | Tabela gerada com as 495 combinacoes possiveis. |
| `src/SportingData.Application/Models/Requests.cs` | DTOs de entrada: login, registro, equipe, jogador, partida, metrica, filtros e importacao. |
| `src/SportingData.Application/Models/Responses.cs` | DTOs de saida: respostas da API, importacao, torneio e payloads externos. |
| `src/SportingData.Application/Services/AuthService.cs` | Regra de login/registro, validacao de usuario e emissao de token. |
| `src/SportingData.Application/Services/DomainServices.cs` | Services principais de equipe, jogador, partida, metrica e importacao. |
| `src/SportingData.Application/Services/MetricSyncService.cs` | Orquestra sincronizacao de metricas SofaScore para uma equipe. |

### Contratos principais

| Interface | Papel |
| --- | --- |
| `IUserRepository` | Busca e cria usuarios. |
| `ITeamRepository` | Busca, valida unicidade e cria equipes. |
| `IPlayerRepository` | Busca e cria jogadores. |
| `IMatchRepository` | Busca, filtra e valida duplicidade de partidas. |
| `IMetricRepository` | Busca, filtra e cria metricas. |
| `IUnitOfWork` | Salva mudancas e executa transacoes. |
| `IExternalSportsDataService` | Busca dados do FootballData e torneios. |
| `IPlayerProfileEnrichmentService` | Enriquece jogadores via SofaScore. |
| `IExternalMetricDataService` | Busca metricas externas de equipe/jogadores. |

## Projeto `SportingData.Domain`

Camada mais estavel do sistema. Guarda entidades e enums.

| Arquivo | Funcao |
| --- | --- |
| `src/SportingData.Domain/SportingData.Domain.csproj` | Projeto do dominio. |
| `src/SportingData.Domain/Common/AuditableEntity.cs` | Base com `Id`, datas de criacao/atualizacao e `IsArchived`. |
| `src/SportingData.Domain/Entities/Entities.cs` | Entidades `User`, `Team`, `Player`, `Match` e `Metric`. |
| `src/SportingData.Domain/Enums/AppEnums.cs` | Enums de papel do usuario e escopo da metrica. |

### Entidades

| Entidade | O que representa |
| --- | --- |
| `User` | Usuario do sistema, com e-mail, senha hash e role. |
| `Team` | Equipe ou selecao, com nome, sigla, pais, treinador, escudo e ID SofaScore opcional. |
| `Player` | Jogador vinculado a uma equipe, com dados esportivos e perfil SofaScore opcional. |
| `Match` | Partida entre duas equipes, com data, competicao, estadio, placar opcional e ID SofaScore opcional. |
| `Metric` | Indicador numerico de jogador, equipe ou partida. |

## Projeto `SportingData.Infrastructure`

Camada de detalhes tecnicos: banco, repositorios, JWT, providers externos e cache.

| Arquivo | Funcao |
| --- | --- |
| `src/SportingData.Infrastructure/SportingData.Infrastructure.csproj` | Projeto da infraestrutura e suas dependencias. |
| `src/SportingData.Infrastructure/DependencyInjection.cs` | Configura EF Core, options, repositorios, JWT, seeder e HttpClients externos. |
| `src/SportingData.Infrastructure/Persistence/SportingDataDbContext.cs` | Mapeia tabelas, relacionamentos, indices, constraints e filtros globais. |
| `src/SportingData.Infrastructure/Persistence/RepositoryImplementations.cs` | Implementa repositorios com EF Core. |
| `src/SportingData.Infrastructure/Persistence/DatabaseSeeder.cs` | Cria administrador demonstrativo em ambiente de desenvolvimento. |
| `src/SportingData.Infrastructure/Persistence/ExternalImportSnapshot.cs` | Entidade de cache para payloads externos no PostgreSQL. |
| `src/SportingData.Infrastructure/Services/SecurityAndImportServices.cs` | Implementa senha, JWT, FootballData, cache, importacao externa e dados de torneio. |
| `src/SportingData.Infrastructure/Services/SofaScorePlayerEnrichmentService.cs` | Busca e associa dados de jogadores via SofaScore/RapidAPI. |
| `src/SportingData.Infrastructure/Services/SofaScoreMetricDataService.cs` | Busca metricas SofaScore gerais e por partida. |
| `src/SportingData.Infrastructure/Services/SofaScoreRequestLimiter.cs` | Controla intervalo minimo entre chamadas SofaScore. |

### Migrations

| Arquivo | Funcao |
| --- | --- |
| `20260609133003_InitialCreate.cs` | Migration inicial com tabelas principais. |
| `20260609133003_InitialCreate.Designer.cs` | Snapshot gerado da migration inicial. |
| `20260609193340_AddExternalImportSnapshots.cs` | Adiciona tabela de cache externo. |
| `20260609193340_AddExternalImportSnapshots.Designer.cs` | Snapshot gerado dessa migration. |
| `20260611190007_AddSofaScorePlayerProfile.cs` | Adiciona campos SofaScore no perfil de jogador. |
| `20260611190007_AddSofaScorePlayerProfile.Designer.cs` | Snapshot gerado dessa migration. |
| `20260611202004_AddSofaScoreMetricContext.cs` | Adiciona contexto SofaScore para metricas e partidas. |
| `20260611202004_AddSofaScoreMetricContext.Designer.cs` | Snapshot gerado dessa migration. |
| `SportingDataDbContextModelSnapshot.cs` | Estado atual do modelo EF Core. |

Arquivos `.Designer.cs` e `ModelSnapshot` sao gerados pelo EF Core. Normalmente nao se edita manualmente.

## Pasta `tests`

Testes automatizados em xUnit. Eles protegem regras de negocio, importacao, configuracao e integracoes com respostas fake.

| Arquivo | Funcao |
| --- | --- |
| `tests/SportingData.Api.Tests/SportingData.Api.Tests.csproj` | Projeto de testes. |
| `tests/SportingData.Api.Tests/ServiceTests.cs` | Testa services principais, autorizacao, CRUD, importacao e regras de consistencia. |
| `tests/SportingData.Api.Tests/DotEnvLoaderTests.cs` | Testa carregamento de `.env` e precedencia de variaveis. |
| `tests/SportingData.Api.Tests/ExternalSportsDataServiceTests.cs` | Testa provider FootballData, cache, torneios e mapeamentos. |
| `tests/SportingData.Api.Tests/MetricSyncServiceTests.cs` | Testa persistencia de metricas externas e deduplicacao. |
| `tests/SportingData.Api.Tests/SofaScoreMetricDataServiceTests.cs` | Testa leitura/mapeamento de metricas SofaScore. |
| `tests/SportingData.Api.Tests/SofaScorePlayerEnrichmentServiceTests.cs` | Testa enriquecimento de jogadores via SofaScore. |

## Como uma requisicao atravessa o projeto

Exemplo: criar uma equipe.

```text
POST /api/teams
  -> TeamsController.Create
  -> ITeamService.CreateAsync
  -> TeamService.CreateAsync
  -> ITeamRepository.ExistsByNameAsync / ExistsByShortCodeAsync
  -> TeamRepository.AddAsync
  -> SportingDataDbContext.SaveChangesAsync
  -> PostgreSQL
```

Exemplo: importar Champions League.

```text
POST /api/imports/real?competitionCode=CL&season=2025
  -> ImportsController.ImportReal
  -> ImportService.ImportAsync
  -> ExternalSportsDataService.FetchAsync
  -> cache em external_import_snapshots ou football-data.org
  -> TeamCodeUtility para siglas seguras
  -> repositorios EF Core
  -> PostgreSQL
```

Exemplo: sincronizar metricas SofaScore.

```text
POST /api/imports/metrics
  -> ImportsController.SyncMetrics
  -> MetricSyncService.SyncAsync
  -> SofaScoreMetricDataService.FetchAsync
  -> SofaScoreRequestLimiter e cache
  -> MetricRepository / MatchRepository / TeamRepository
  -> PostgreSQL
```

## Arquivos que nao devem receber segredo real

Nunca colocar token real em:

- `README.md`
- `.env.example`
- `appsettings.json`
- `appsettings.Development.json`
- testes
- prints ou documentacao

Use apenas `.env` local para:

```text
ExternalProvider__ApiToken=...
RapidApi__ApiKey=...
```

## Pontos de manutencao

- Para adicionar uma nova competicao, comece por `ImportCompetitionCatalog.cs`.
- Para mudar regras de siglas, altere `TeamCodeUtility.cs` e adicione teste.
- Para alterar banco, crie nova migration; nao edite migrations antigas depois que elas forem usadas.
- Para mudar UI, edite `index.html`, `styles.css` e `app.js`.
- Para alterar regra de negocio, prefira `SportingData.Application/Services`.
- Para alterar provider externo, prefira `SportingData.Infrastructure/Services`.
- Para documentar uso, atualize `README.md` ou `docs/how-to-use.md`.

