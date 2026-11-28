# ADR 0008: `SUM` de conjunto vazio é `NULL`

- Status: aceito (Fase 2, decisão D6 do plano)
- Data: 2026-11-28

## Contexto

No SQL, `SUM` sobre nenhum valor (tabela vazia, `WHERE` que não casa ou coluna só de nulos) devolve `NULL`.
O LINQ devolve `0`. A Fase 1 seguia o LINQ, o que escondia a diferença entre "somou e deu zero" e "não havia o que somar".

## Decisão

- `Query<T>.Sum` e `Aggregators.Sum<TNumber>()` devolvem `TNumber?`: `null` quando nada foi somado.
- Novos `Query<T>.SumOrZero` e `Aggregators.SumOrZero<TNumber>()` equivalem a `COALESCE(SUM(x), 0)`.
- A soma continua `checked`: estouro lança `OverflowException`, como no SQL.

## Consequências

- **Quebra de API**: o tipo de retorno de `Sum` muda de `TNumber` para `TNumber?`. Código como `decimal total = q.Sum(...)`
  deixa de compilar; troque por `SumOrZero` ou trate o nulo. A quebra é intencional: o compilador aponta cada lugar
  em que a diferença importa.
- `Aggregators.Sum<TNumber>()` agora exige `TNumber : struct`.
- `Average`, `Min` e `Max` já devolviam "sem valor" para conjunto vazio; agora `Sum` é coerente com eles.
