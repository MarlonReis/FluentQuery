# Cobertura SQL do FluentQuery

Mapa de cada recurso SQL para a API correspondente. "Paridade" indica que o resultado é comparado com o SQLite em
`tests/FluentQuery.ParityTests`. Regras de `NULL`: [semantica-null.md](semantica-null.md).

## Predicados (WHERE)

| SQL | FluentQuery | Paridade |
|---|---|---|
| `=`, `<>`, `>`, `>=`, `<`, `<=` | `.Where(c).EqualTo(v)`, `NotEqualTo`, `GreaterThan`, `GreaterThanOrEqualTo`, `LessThan`, `LessThanOrEqualTo` | sim |
| `col1 = col2` | `EqualToColumn`, `NotEqualToColumn`, `GreaterThanColumn`, `LessThanColumn` | sim |
| `BETWEEN`, `NOT BETWEEN` | `Between`, `Not().Between` | sim |
| `IN`, `NOT IN` (lista ou subconsulta) | `In(...)`, `Not().In(...)` | sim |
| `IS [NOT] NULL` | `IsNull`, `IsNotNull` | sim |
| `IS [NOT] DISTINCT FROM` | `IsDistinctFrom`, `IsNotDistinctFrom`, `IsDistinctFromColumn` | sim |
| `LIKE ... [ESCAPE]`, `ILIKE` | `Like`, `ILike` | sim |
| `SIMILAR TO` | `SimilarTo` (tempo linear) | não (SQLite não tem) |
| `~` (regex) | `Matches` (com timeout) | não |
| `op ANY (...)`, `op ALL (...)` | `Any(SqlComparison, valores)`, `All(...)` | não (SQLite não tem) |
| `EXISTS`, `NOT EXISTS` | `WhereExists`, `WhereNotExists`, `OrExists` | sim |
| `AND`, `OR`, `NOT`, parênteses | `.And`, `.Or`, `AndGroup`, `OrGroup`, `AndNotGroup`, `OrNotGroup` | sim |

## Funções escalares (`using static FluentQuery.Functions.SqlFunctions;`)

Texto: `Upper`, `Lower`, `Trim`, `LTrim`, `RTrim`, `Length`, `Substring`, `Left`, `Right`, `Replace`, `Position`,
`Concat` (`||`), `ConcatWs`, `LPad`, `RPad`, `Repeat`, `Reverse`.
Números: `Abs`, `Sign`, `Round`, `Floor`, `Ceiling`, `Mod`, `Power`, `Sqrt`.
Nulos: `Coalesce`, `NullIf`, `Greatest`, `Least`.
Datas: `Extract`, `DateTrunc`, `DateAdd`, `DateDiff` (com `DatePart`).
Paridade: as funções de texto, `Coalesce`, `NullIf`, `Abs` e `Mod`.

## Agregações (`Aggregators`)

`Sum`, `SumOrZero`, `Average`, `AverageAsDouble`, `Min`, `Max`, `Count`, `CountDistinct`, `CountRows` (`COUNT(*)`),
`StringAgg`, `ArrayAgg`, `BoolAnd` (`EVERY`), `BoolOr`, `VarianceSample`, `VariancePopulation`, `StdDevSample`,
`StdDevPopulation`, `Median`, `PercentileCont`, `PercentileDisc`, `Mode`, `AnyValue`, `BitAnd`, `BitOr`, `BitXor`.

Modificadores: `.Filter(v => ...)` e `q.Aggregate(col, agg, w => w.Where(...))` (`FILTER (WHERE ...)`), `.Distinct()`
(`agg(DISTINCT x)`). Em grupos: `g.AggregateWith(col, agg)`.

## Agrupamento

| SQL | FluentQuery |
|---|---|
| `GROUP BY ... HAVING` | `GroupBy(...).Having(...)` |
| `GROUPING SETS` | `GroupingSets(k1, k2, (true, false), ...)` |
| `ROLLUP`, `CUBE` | `Rollup(k1, k2)`, `Cube(k1, k2)` (1 a 3 colunas) |
| `GROUPING()`, `GROUPING_ID()` | `g.Key1.IsMissing`, `g.GroupingId` |

## Junções

| SQL | FluentQuery | Paridade |
|---|---|---|
| `INNER`, `LEFT`, `RIGHT`, `FULL`, `CROSS JOIN` | `InnerJoin`, `LeftJoin`, `RightJoin`, `FullJoin`, `CrossJoin` | parcial |
| `JOIN ... USING (...)` | `InnerJoinUsing`, `LeftJoinUsing` | sim |
| `NATURAL JOIN` | `NaturalJoin` | sim |
| `CROSS APPLY` / `LATERAL` | `CrossApply` | não |
| `OUTER APPLY` / `LEFT JOIN LATERAL` | `OuterApply` | não |

## Subconsultas e CTE

| SQL | FluentQuery | Paridade |
|---|---|---|
| Subconsulta escalar | `q.Select(...).AsScalar()` (erro se houver mais de uma linha) | sim |
| `IN (SELECT ...)` | `In(outraConsulta)` | sim |
| `WITH cte AS (...)` | uma variável C# | n/a |
| `WITH RECURSIVE ... UNION ALL` | `Query.WithRecursive(ancora, passo)` | sim |
| `WITH RECURSIVE ... UNION` | `Query.WithRecursiveDistinct(ancora, passo)` | sim |

## Conjuntos

`Union`, `UnionAll`, `Intersect`, `IntersectAll`, `Except`, `ExceptAll`. Paridade: `UNION`, `INTERSECT` e `EXCEPT`
(o SQLite não tem as versões `ALL` de `INTERSECT` e `EXCEPT`).

## Janelas

| SQL | FluentQuery | Paridade |
|---|---|---|
| `ROW_NUMBER`, `RANK`, `DENSE_RANK` | `WithRowNumber`, `WithRank`, `WithDenseRank` | sim |
| `NTILE`, `PERCENT_RANK`, `CUME_DIST` | `WindowFunctions.Ntile`, `PercentRank`, `CumeDist` | sim |
| `LAG`, `LEAD` | `WithLag`, `WithLead` | sim |
| `FIRST_VALUE`, `LAST_VALUE`, `NTH_VALUE` | `WindowFunctions.FirstValue`, `LastValue`, `NthValue` | sim |
| `agg(x) OVER (... frame)` | `WithAggregate(valor, agregador, orderBy, frame)` | sim |
| `ROWS`/`RANGE`/`GROUPS BETWEEN ...` | `WindowFrame.Rows/Range/Groups(FrameBound...)` | sim |
| `EXCLUDE CURRENT ROW/GROUP/TIES` | `frame.Excluding(FrameExclusion...)` | sim |
| `WINDOW w AS (...)` | `WindowSpec<T, TOrder>` | n/a |

## Outros

| SQL | FluentQuery |
|---|---|
| `ORDER BY ... NULLS FIRST/LAST` | `OrderBy(c, NullOrdering.First/Last/SqlServer)` |
| `OFFSET`/`FETCH` | `Skip`/`Take` |
| `FETCH FIRST n ROWS WITH TIES` | `TakeWithTies(n)` |
| `PIVOT`, `UNPIVOT` | `Pivot(...)`, `Unpivot(...)` |
| `GENERATE_SERIES` | `Query.GenerateSeries(...)` (números e datas) |
| `TABLESAMPLE BERNOULLI ... REPEATABLE` | `Sample(percentual, semente)` |
| `CASE WHEN` | `Case.When(...)` |
