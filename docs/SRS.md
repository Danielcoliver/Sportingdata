# SRS - sportingdata

## 1. Visao geral
Este documento descreve os requisitos funcionais e nao funcionais do sistema `sportingdata`, backend de analise esportiva construido para servir um futuro frontend de login e consultas.

## 2. Escopo funcional
O sistema fornece autenticacao segura, armazenamento de credenciais, CRUD das principais entidades do dominio esportivo, filtros de consulta, importacao inicial de dados e documentacao de API.

## 3. Requisitos funcionais
- `RF01`: permitir cadastro de usuarios com nome, e-mail, senha e papel, exceto criacao publica de administradores.
- `RF02`: permitir login com emissao de token JWT.
- `RF03`: permitir criar, listar, detalhar, atualizar e arquivar equipes.
- `RF04`: permitir criar, listar, detalhar, atualizar e arquivar jogadores.
- `RF05`: permitir criar, listar, detalhar, atualizar e arquivar partidas.
- `RF06`: impedir cadastro duplicado de partidas com mesmos times e mesma data.
- `RF07`: permitir criar, listar, detalhar, atualizar e arquivar metricas.
- `RF08`: permitir filtrar partidas por time e intervalo de datas.
- `RF09`: permitir filtrar metricas por jogador, time, partida e nome.
- `RF10`: permitir importar dados esportivos de fonte externa configuravel ou carga padrao.
- `RF11`: expor documentacao Swagger com endpoints, modelos e autenticacao Bearer.
- `RF12`: retornar erros padronizados quando houver validacao, conflito, autenticacao invalida ou recurso inexistente.

## 4. Requisitos nao funcionais
- `RNF01`: o backend deve ser desenvolvido em `C#` com `.NET 8`.
- `RNF02`: a persistencia deve usar PostgreSQL com ORM `Entity Framework Core`.
- `RNF03`: o banco deve poder ser executado localmente com Docker.
- `RNF04`: senhas nao devem ser armazenadas em texto puro.
- `RNF05`: a API deve utilizar autenticacao baseada em JWT.
- `RNF06`: a arquitetura deve ser modular, separando API, aplicacao, dominio e infraestrutura.
- `RNF07`: a API deve ser de facil entendimento e estar documentada.
- `RNF08`: o codigo deve seguir boas praticas de Clean Code e nomes consistentes.
- `RNF09`: o sistema deve possuir pelo menos 5 testes automatizados.

## 5. Regras de rastreabilidade
| BRD | SRS relacionado |
| --- | --- |
| `RB01` | `RF03`, `RF04`, `RF05` |
| `RB02` | `RF10` |
| `RB03` | `RF07` |
| `RB04` | `RF08`, `RF09` |
| `RB06` | `RF03` a `RF07`, `RNF02` |
| `RB08` | `RF01`, `RF02`, `RNF04`, `RNF05` |
| `RN03` | `RF06` |
| `RN04` | `RF03` a `RF07` com arquivamento logico |

## 6. Modelo de dados resumido
- `User`: controla autenticacao e perfis.
- `Team`: representa equipe esportiva.
- `Player`: representa atleta vinculado a uma equipe.
- `Match`: registra confronto entre duas equipes.
- `Metric`: armazena indicadores de jogador, equipe ou partida.

## 7. Restricoes
- O frontend nao faz parte desta entrega.
- A importacao externa pode operar com payload padrao enquanto a fonte definitiva nao e conectada.
