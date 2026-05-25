# BRD - sportingdata

## 1. Introducao
O `sportingdata` e uma plataforma de analise de dados para times esportivos. O objetivo do sistema e centralizar informacoes de equipes, jogadores, partidas e metricas de desempenho para reduzir uso de planilhas, padronizar o armazenamento historico e apoiar a tomada de decisao.

## 2. Objetivos de negocio
- Melhorar a analise de desempenho esportivo.
- Reduzir trabalho manual na coleta e organizacao de dados.
- Facilitar a geracao de consultas e relatorios.
- Apoiar decisoes de comissao tecnica, analistas e diretoria.
- Preservar o historico de dados esportivos.

## 3. Escopo
### Inclui
- Cadastro e consulta de equipes, jogadores, partidas e metricas.
- Controle de acesso por usuario.
- Importacao de dados esportivos.
- Persistencia em banco relacional.
- Exposicao de API segura para um futuro frontend de login e consulta.

### Nao inclui
- Streaming ao vivo.
- Sistema de apostas.
- Dashboard frontend completo nesta versao de entrega.

## 4. Stakeholders
- Comissao tecnica: utiliza dados para decisoes esportivas.
- Analistas: operam o sistema e acompanham metricas.
- Diretoria: acompanha resultados consolidados.
- Equipe de TI: desenvolve e mantem a solucao.

## 5. Requisitos de negocio
- `RB01`: o sistema deve permitir cadastrar e consultar partidas, equipes e jogadores.
- `RB02`: o sistema deve importar dados de fontes externas.
- `RB03`: o sistema deve gerar metricas de desempenho.
- `RB04`: o sistema deve permitir filtros por data, time e jogador.
- `RB05`: o sistema deve apresentar dashboards simples ou disponibilizar dados para esse consumo.
- `RB06`: o sistema deve armazenar historico de dados.
- `RB07`: o sistema deve permitir comparacao entre jogadores e equipes.
- `RB08`: o sistema deve ter controle de acesso por usuario.

## 6. Regras de negocio
- `RN01`: apenas usuarios autorizados podem acessar o sistema.
- `RN02`: dados importados devem ser validados antes do armazenamento.
- `RN03`: nao pode haver duplicidade de partidas.
- `RN04`: dados historicos nao devem ser apagados fisicamente.
- `RN05`: metricas devem seguir padrao definido de nome, escopo e unidade.
- `RN06`: em caso de falha da fonte externa, o sistema deve tratar erro com elegancia e permitir nova tentativa.

## 7. Solucao proposta
O backend `sportingdata` foi planejado em `C#/.NET` com arquitetura limpa, Entity Framework Core e PostgreSQL em container Docker. A API disponibiliza autenticacao JWT, operacoes CRUD completas para entidades principais, filtros de consulta, endpoint de importacao e documentacao Swagger.

## 8. Criterios de sucesso
- Usuarios autenticam com seguranca.
- Dados esportivos podem ser cadastrados e consultados sem planilhas manuais.
- Partidas duplicadas sao rejeitadas.
- Historico permanece preservado via arquivamento logico.
- O sistema pode ser executado localmente com configuracao documentada.
