# ADR 0004: `Maybe<T>` no lado opcional de JOINs externos, em LAG/LEAD e em CASE sem ELSE

- Status: aceito (Fase 1, decisão D8)
- Data: 2026-11-28

## Contexto

O código original usava `default` para "não há linha" (`LeftJoin`, `RightJoin`, `FullJoin`), "não há linha anterior"
(`WithLag`/`WithLead`) e "nenhum ramo" (`CaseExpression.End`). Para structs, `default` é um valor válido (0, `false`),
então o resultado ficava indistinguível de um dado real, o que diverge do SQL (`NULL`).

## Decisão

- `LeftJoin(..., Func<T, Maybe<TOther>, TResult>)`, `RightJoin(..., Func<Maybe<T>, TOther, TResult>)`,
  `FullJoin(..., Func<Maybe<T>, Maybe<TOther>, TResult>)`.
- `WithLag`/`WithLead` devolvem `(T Item, Maybe<TValue> Value)` e aceitam `defaultValue` (o terceiro argumento do SQL).
- `CaseExpression.End()` devolve `Func<T, Maybe<TResult>>`.
- Para ergonomia: `Maybe<T>.Select(...)`, `ToNullable()` (structs) e `OrNull()` (referências).

## Consequências

- **Quebra de API** nessas assinaturas (CHANGELOG). Migração: `v?.Id` vira `v.Select(x => x.Id).ToNullable()`
  ou `v.OrNull()?.Id`.
