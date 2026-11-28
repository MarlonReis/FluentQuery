# ADR 0005: `Query<T>` como fachada sobre componentes internos

- Status: aceito (Fase 1)
- Data: 2026-11-28

## Decisão

- `Query<T>` guarda apenas um `QueryState<T>` imutável (fonte, árvore de predicados, ordenação, paginação, opções).
- WHERE vira uma árvore de `IPredicate<T>`; cada operador é um `IValueOperator<TProp>`. A árvore também gera o
  `ToString()` da consulta em sintaxe SQL e servirá de base para `ToSql(dialeto)` (item 4.9).
- Agregações, janelas e junções ficam em componentes próprios (`Internal/Aggregation`, `Internal/Windows`,
  `Internal/Joins`) com interfaces públicas de extensão.
- Toda consulta carrega `FluentQueryOptions`; consultas derivadas herdam as opções.
- `Query.From(source, options)`, `AsQuery(options)`, `IQueryFactory` e `services.AddFluentQuery()` são as raízes de composição.

## Alternativas descartadas

- Métodos de extensão em vez de métodos de instância: competiriam com o LINQ na resolução de sobrecarga (ver `docs/SOLID.md`).
- Delegates `Func<T, bool>` combinados (desenho original): não permitem descrever a consulta nem trocar a lógica booleana
  pela de três valores sem reescrever tudo.
