# SRS - sportingdata

## 1. Visao geral
Este documento descreve os requisitos funcionais e nao funcionais do sistema `sportingdata`, API de analise esportiva com uma interface web local para demonstracao.

## 2. Escopo funcional
O sistema fornece autenticacao segura, armazenamento de credenciais, CRUD das principais entidades do dominio esportivo, filtros de consulta, importacao inicial de dados e documentacao de API.

## 3. Requisitos funcionais
- `RF01`: permitir cadastro de usuarios com nome, e-mail, senha e papel, exceto criacao publica de administradores.
- `RF02`: permitir login com sessao baseada em JWT transportado por cookie `HttpOnly`.
- `RF03`: permitir criar, listar, detalhar, atualizar e arquivar equipes.
- `RF04`: permitir criar, listar, detalhar, atualizar e arquivar jogadores.
- `RF05`: permitir criar, listar, detalhar, atualizar e arquivar partidas.
- `RF06`: impedir cadastro duplicado de partidas com mesmos times e mesma data.
- `RF07`: permitir criar, listar, detalhar, atualizar e arquivar metricas.
- `RF08`: permitir filtrar partidas por time e intervalo de datas.
- `RF09`: permitir filtrar metricas por jogador, time, partida e nome.
- `RF10`: permitir importar dados esportivos de fonte externa configuravel ou carga padrao.
- `RF11`: importar treinador e elenco quando fornecidos pela resposta de equipes da fonte externa.
- `RF12`: expor documentacao Swagger com endpoints, modelos e autenticacao Bearer.
- `RF13`: retornar erros padronizados quando houver validacao, conflito, autenticacao invalida ou recurso inexistente.
- `RF14`: permitir registrar partidas agendadas sem placar e exigir os dois placares quando houver resultado.
- `RF15`: garantir que cada metrica referencie apenas o jogador, equipe ou partida correspondente ao seu escopo.
- `RF16`: permitir que o administrador selecione competicao e temporada a cada importacao real, sem reiniciar a API.

## 4. Requisitos nao funcionais
- `RNF01`: o backend deve ser desenvolvido em `C#` com `.NET 8`.
- `RNF02`: a persistencia deve usar PostgreSQL com ORM `Entity Framework Core`.
- `RNF03`: o banco deve poder ser executado localmente com Docker.
- `RNF04`: senhas nao devem ser armazenadas em texto puro.
- `RNF05`: a API deve utilizar autenticacao baseada em JWT, sem expor o token ao JavaScript do frontend.
- `RNF06`: a arquitetura deve ser modular, separando API, aplicacao, dominio e infraestrutura.
- `RNF07`: a API deve ser de facil entendimento e estar documentada.
- `RNF08`: o codigo deve seguir boas praticas de Clean Code e nomes consistentes.
- `RNF09`: o sistema deve possuir pelo menos 5 testes automatizados.
- `RNF10`: alteracoes de schema devem ser controladas por migrations do Entity Framework Core.
- `RNF11`: uma importacao deve ser persistida de forma atomica.
- `RNF12`: respostas externas bem-sucedidas devem ser reutilizadas por cache PostgreSQL configuravel.
- `RNF13`: chamadas externas devem ser serializadas e respeitar intervalo minimo configuravel.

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
- O frontend e uma interface demonstrativa sem framework e sem persistencia de historico de importacao.
- A importacao e disparada manualmente; nao existe agendamento automatico nesta entrega.
- A sessao do navegador deve usar cookie `HttpOnly`; armazenamento de JWT em `localStorage` ou `sessionStorage` nao e permitido.
- Comparacoes dedicadas entre jogadores e equipes permanecem fora desta entrega.
