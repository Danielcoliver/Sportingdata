# Planejamento de execucao

## Objetivo
Organizar a entrega do projeto `sportingdata` com evidencias de fases, cronograma e divisao de trabalho.

## Fases
1. Levantamento e documentacao
   - Consolidar BRD.
   - Especificar requisitos funcionais e nao funcionais no SRS.
   - Definir tema, entidades e regras principais.
2. Arquitetura e modelagem
   - Estruturar solution em camadas.
   - Modelar entidades, relacionamentos e regras de persistencia.
   - Definir autenticacao, banco, Swagger e estrategia de erros.
3. Implementacao backend
   - Criar API de autenticacao.
   - Implementar CRUDs de `teams`, `players`, `matches` e `metrics`.
   - Implementar filtros e importacao.
4. Qualidade e entrega
   - Adicionar testes automatizados.
   - Produzir diagramas.
   - Revisar README e guia de execucao.

## Divisao de tarefas sugerida
- Analise de negocio: consolidacao do BRD e SRS.
- Arquitetura de software: definicao de camadas e padroes.
- Backend/API: autenticacao, CRUD, filtros, importacao e tratamento de erros.
- Banco de dados: modelagem, ORM e container Docker.
- Qualidade: testes automatizados, Swagger, README e revisao final.

## Cronograma proposto
- Semana 1: levantamento de requisitos, BRD, SRS e modelagem inicial.
- Semana 2: estrutura da solution, dominio, persistencia e autenticacao.
- Semana 3: CRUDs, filtros, importacao, Swagger e tratamento de excecoes.
- Semana 4: testes, diagramas, README e validacao final.

## Evidencia visual
```mermaid
gantt
    title sportingdata - Cronograma
    dateFormat  YYYY-MM-DD
    section documentacao
    BRD_e_SRS              :done, doc1, 2026-05-24, 2d
    Planejamento           :done, doc2, 2026-05-25, 1d
    section arquitetura
    Modelagem_e_camadas    :active, arch1, 2026-05-26, 3d
    section implementacao
    Autenticacao_e_CRUDs   :impl1, 2026-05-29, 5d
    Importacao_e_Swagger   :impl2, 2026-06-03, 3d
    section validacao
    Testes_e_Readme        :qa1, 2026-06-06, 3d
    Diagramas_finais       :qa2, 2026-06-06, 3d
```
