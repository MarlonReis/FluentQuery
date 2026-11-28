# ADR 0007: posição padrão dos nulos na ordenação

- Status: aceito (Fase 2, decisão D5 do plano)
- Data: 2026-11-28

## Contexto

O padrão SQL deixa a posição padrão dos nulos para cada implementação. PostgreSQL e Oracle tratam o nulo como
**maior** que qualquer valor (`NULLS LAST` no `ASC`, `NULLS FIRST` no `DESC`); SQL Server, SQLite e MySQL o tratam
como **menor**. Até a Fase 1 o FluentQuery seguia o SQL Server.

## Decisão

- `NullOrdering.Default` passa a ser "o nulo é o maior valor" (PostgreSQL/Oracle), a convenção mais próxima da
  ideia de `NULLS LAST` como leitura natural de um relatório crescente.
- Novo valor `NullOrdering.SqlServer` reproduz o comportamento antigo (e também SQLite e MySQL).
- `First` e `Last` continuam absolutos (aplicados depois da direção).
- `ToString()` sempre escreve `NULLS FIRST` ou `NULLS LAST`, para que o texto tenha o mesmo significado em qualquer banco.

## Consequências

- **Quebra de comportamento**: quem ordenava colunas com nulos sem informar `NullOrdering` vê os nulos no outro
  extremo. Para manter o resultado antigo, passe `NullOrdering.SqlServer`.
- As funções de janela (`RowNumber`, `Rank`, `Lag`...) usam a mesma regra.
- Os testes de paridade conferem `Default` contra `NULLS LAST`/`NULLS FIRST` explícitos e `SqlServer` contra o
  padrão do SQLite.
