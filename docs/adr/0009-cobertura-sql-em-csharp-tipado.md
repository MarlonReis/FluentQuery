# ADR 0009: como a cobertura SQL da Fase 3 foi traduzida para C# tipado

- Status: aceito (Fase 3)
- Data: 2026-11-28

## Contexto

Os itens 4.1 a 4.7 do brief pedem recursos de SQL que, num banco, dependem de nomes de coluna em texto
(`USING`, `NATURAL`, `PIVOT`) ou de tipos dinâmicos (`GROUPING SETS` com colunas variáveis). O FluentQuery é
fortemente tipado, sem dependências e voltado a AOT. Cada recurso precisou de uma tradução.

## Decisões

1. **Funções escalares** (`FluentQuery.Functions.SqlFunctions`) são métodos estáticos comuns, com a regra
   "nulo entra, nulo sai". "Registrar" uma função é escrever um método estático com a mesma convenção. Não há
   registro por nome, porque as expressões são C# e o compilador já resolve os nomes.
2. **`MemberPath` (quebra de comportamento):** em métodos estáticos comuns, um caminho nulo dentro de um argumento
   anulável agora vira `null` só naquele argumento, em vez de anular a coluna inteira. Assim,
   `Coalesce(f.Departamento!.Nome, "?")` devolve `"?"` quando `Departamento` é nulo, como uma coluna `NULL` passada a uma
   função SQL. Métodos de extensão e de instância continuam como antes.
3. **`ANY`/`ALL`** recebem um `SqlComparison` e qualquer sequência (inclusive outra consulta, como subconsulta). A
   sequência é materializada na construção, como no `IN`.
4. **`GROUPING SETS`/`ROLLUP`/`CUBE`** têm sobrecargas para 1 a 3 colunas e devolvem `GroupingRow` com as chaves em
   `Maybe<T>`. `Maybe.None` (ausente) é a coluna agregada (`GROUPING() = 1`) e `Maybe.Null` é o grupo de valores nulos.
   É a distinção que o SQL faz com `GROUPING()` e que o `Maybe` já carrega.
5. **`USING` e `NATURAL JOIN`** usam propriedades públicas de mesmo nome e tipo, lidas por reflexão uma vez e
   compiladas em seguida (com cache). `USING` recebe os nomes (use `nameof`). `NATURAL` sem colunas comuns vira
   `CROSS JOIN`, como no SQL. A reflexão será anotada para trimming/AOT na Fase 6.
6. **`LATERAL`/`APPLY`** são `CrossApply` e `OuterApply`, com a subconsulta correlacionada como `Func`.
7. **CTE comum** é uma variável C#. **`WITH RECURSIVE`** é `Query.WithRecursive` (UNION ALL) e `Query.WithRecursiveDistinct`
   (UNION), em fluxo, com limite de iterações (padrão 1000) para não travar em dados com ciclos.
8. **Frames de janela:** `WindowFrame` (ROWS, RANGE, GROUPS e EXCLUDE) e `WindowPartition.FrameIndexes`, que também
   ficam disponíveis para funções de janela próprias. `RANGE` com deslocamento exige `ORDER BY` numérico ou de data,
   com datas medidas em dias (o SQL usa `INTERVAL`). O frame padrão é o do SQL: `RANGE UNBOUNDED PRECEDING AND CURRENT ROW`.
9. **`PIVOT`** recebe a lista de colunas opcionalmente (o `IN (...)` do SQL Server). Sem ela, usa os valores distintos.
   **`UNPIVOT`** recebe pares nome/valor e descarta nulos, salvo com `includeNulls`.
10. **`TABLESAMPLE`** implementa só `BERNOULLI` (por linha), com `REPEATABLE` via semente. `SYSTEM` (por página) não
    faz sentido em memória.

## Consequências

- Os testes de paridade com o SQLite subiram de 70 para 135 casos (junções, conjuntos, recursão, `FILTER`, frames).
- `PERCENTILE_CONT`, `MEDIAN`, `ROLLUP`, `PIVOT` e `WITH TIES` não existem no SQLite. Esses recursos foram testados
  contra valores calculados à mão (`tests/FluentQuery.Tests`).
- O custo de agregações com frame é O(n × tamanho do frame) por partição. É suficiente para dados em memória, e uma
  versão incremental fica para depois dos benchmarks da Fase 6, se eles indicarem necessidade.
