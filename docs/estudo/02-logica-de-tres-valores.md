# 02. Lógica de três valores

## `SqlBool`

`SqlBool` é um `struct` de um byte com três estados: `True` (+1), `False` (-1) e `Unknown` (0, o valor
`default`). Os operadores seguem as tabelas do SQL:

| `AND` | T | U | F |
| --- | --- | --- | --- |
| **T** | T | U | F |
| **U** | U | U | F |
| **F** | F | F | F |

`OR` é o dual (`TRUE` vence), e `NOT UNKNOWN` continua `UNKNOWN`.

```csharp
var u = SqlBool.Unknown;
var e = u & SqlBool.False;     // FALSE: um lado falso decide o AND
var ou = u | SqlBool.True;     // TRUE: um lado verdadeiro decide o OR
var nao = !u;                  // UNKNOWN
var passa = (u | SqlBool.False).IsTrue;   // false: WHERE descarta UNKNOWN
```

## A árvore de predicados

Cada `Where(...).Operador(...)` vira um nó `IPredicate<T>` com `Evaluate(T row) => SqlBool`. Comparações com
`NULL` devolvem `Unknown`; `AndPredicate` e `OrPredicate` fazem curto-circuito só quando o resultado já está
decidido (`FALSE` no `AND`, `TRUE` no `OR`), então um `UNKNOWN` à esquerda ainda avalia a direita.

```cs
// Internal/Predicates/AndPredicate.cs
public SqlBool Evaluate(T row)
{
    var first = Left.Evaluate(row);
    return first.IsFalse ? first : first & Right.Evaluate(row);
}
```

Só no fim, em `PredicateCombiner.ToFunc` e em `QueryState.Execute`, o `SqlBool` vira `bool` com `IsTrue`. Esse é o
único lugar em que `UNKNOWN` se transforma em "não passa", o que garante que `NOT` aplicado a um `UNKNOWN` não
devolva linhas por engano.

## Precedência do `AND`

Em `a OR b AND c`, o SQL liga o `AND` a `b`, não à expressão inteira. A cadeia fluente é lida da esquerda para a
direita, então `PredicateCombiner.Combine` reescreve a árvore: um `AND` que chega depois de um `OR` desce para o
termo mais à direita.

```cs
return current is OrPredicate<T> or
    ? new OrPredicate<T>(or.Left, Combine(or.Right, LogicalOperator.And, next))
    : new AndPredicate<T>(current, next);
```

Para forçar `(a OR b) AND c`, use `AndGroup`/`OrGroup`, que criam um `GroupPredicate` (parênteses).

## `IS TRUE`, `IS FALSE` e `IS DISTINCT FROM`

Testes booleanos nunca devolvem `UNKNOWN`: `NULL IS TRUE` é `FALSE`, e `NOT (NULL IS TRUE)` é `TRUE`.
`BooleanTestPredicate<T,TProp>` implementa isso para colunas `bool` e `bool?`. Da mesma forma, `IsDistinctFrom`
trata `NULL` como um valor comum.

```csharp
var ativos = q.Where(f => f.Ativo).IsTrue().Count();             // Ativo IS TRUE: NULL não entra
var naoAtivos = q.Where(f => f.Ativo).Not().IsTrue().Count();    // Ativo IS NOT TRUE: NULL entra
var semSer5000 = q.Where(f => f.Salario).IsDistinctFrom(5000m).Count();   // inclui quem tem Salario NULL
```

A tabela completa está em [semantica-null.md](../semantica-null.md), e cada linha tem um teste de paridade
contra o SQLite.
