# Fase 0: bugs encontrados

Cada bug corrigido nesta fase tem um teste que ficou vermelho antes da correção
(saída real em [testes-vermelhos.txt](testes-vermelhos.txt)). Os pendentes exigem mudança de API ou de
semântica e estão agendados para a fase indicada.

## Corrigidos na Fase 0

| # | Bug | Teste |
| --- | --- | --- |
| S2 | `WhereExists`/`OrExists` só validavam o delegate na execução | `WhereTests.Exists_NullSubquery_ThrowsAtConstruction` |
| S4 | `Sum`/`Average` davam a volta em silêncio no estouro de inteiros | `AggregationTests.Sum_OverflowThrows_InsteadOfWrapping` |
| S6a | Chave composta (tupla ou tipo anônimo) com parte nula casava em JOIN | `JoinTests.Join_CompositeKeyWithNull_NeverMatches` |
| S6b | Seletor de chave do lado direito era avaliado duas vezes | `JoinTests.Join_EvaluatesKeySelectorOncePerRow` |
| S8 | `CrossJoin` reenumerava o lado direito para cada linha | `JoinTests.CrossJoin_EnumeratesRightSideOnce` |
| S13 | `GroupedQuery.Take(3).Skip(1)` aplicava Skip antes de Take; negativos aceitos | `SetAndGroupTests.GroupedQuery_TakeThenSkip_FollowsCallOrder` |
| S14 | `GroupedQuery.OrderBy` acumulava (sem `ThenBy`) | `SetAndGroupTests.GroupedQuery_OrderByReplaces_ThenByAppends` |
| S17 | `Matches` sem timeout de Regex (ReDoS) | timeout fixo de 1 s; configurável na Fase 6 |
| N1 | Extensões de texto em `Condition<T,string>` geravam CS8620 em colunas `string?` (e vice-versa) | `NullabilityTests.TextOperators_AcceptNullableAndNonNullableColumns` (corrigido com `ICondition<T, out TProp>` covariante) |
| C1 | Núcleo ausente: nada compilava | reconstruído; build sem avisos |

## Pendentes (agendados)

| # | Bug | Fase |
| --- | --- | --- |
| S1 | `NOT (grupo)` com nulo devolve TRUE; precedência AND/OR é da esquerda para a direita | 2 (lógica de três valores) |
| S3 | `Sum` de conjunto vazio devolve 0 (SQL: NULL) | 2 (D6: `Sum` anulável + `SumOrZero`) |
| S5 | `NullOrdering.Default` segue o SQL Server | 2 (D5: padrão ANSI) |
| S7 | Lado ausente de JOIN externo é `default` (0 para structs) | **corrigido na Fase 1** (ADR 0004) |
| S9 | Conjuntos usam igualdade padrão; faltam `INTERSECT ALL`/`EXCEPT ALL` | 3 |
| S10 | `WithLag`/`WithLead` sem linha devolvem `default`; sem valor padrão | **corrigido na Fase 1** |
| S11 | `WithRunningTotal` usa frame ROWS; SQL usa RANGE (empates) e ignora NULL | 3 (frames) |
| S12 | `partitionBy` é `Func<T, object?>` (boxing) | 3 |
| S15 | `CaseExpression.End()` devolve `default` para structs | **corrigido na Fase 1** |
| S16 | `Coalesce` compila as expressões a cada chamada | **corrigido na Fase 1** |
| S18 | `InThePast`/`InTheFuture` usam `DateTime.Now` fixo | **corrigido na Fase 1** |
| S19 | Extensões de data só para `DateTime` | 3 |
| 7.1 | `Min/Max/Where` escondem o LINQ com outro contrato | 5 (analisador FQ0001) |
| 7.2 | `MemberPath.Compile` sem cache | **corrigido na Fase 1** |
