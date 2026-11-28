# ADR 0006: lógica de três valores e precedência `AND` antes de `OR`

- Status: aceito (Fase 2)
- Data: 2026-11-28

## Contexto

Até a Fase 1 cada predicado devolvia `bool`, e uma comparação com `NULL` virava `false`. Isso divergia do SQL em
dois pontos:

1. `NOT (Salario > 6000)` era verdadeiro para quem tem `Salario` nulo. No SQL é `NOT UNKNOWN = UNKNOWN`, e a linha sai.
2. `Where(a).Or(b).And(c)` era avaliado como `(a OR b) AND c` (dobra da esquerda para a direita), mas o `ToString()`
   escrevia `a OR b AND c`, que qualquer banco lê como `a OR (b AND c)`. O texto e o resultado não batiam.

## Decisão

- Novo tipo público `SqlBool` (`True`, `False`, `Unknown`, com `default` = `Unknown`) com os operadores `&`, `|`, `!`
  e `true`/`false` (curto-circuito com `&&`/`||`). A codificação interna (-1, 0, 1) faz `AND` = mínimo,
  `OR` = máximo e `NOT` = negação, que são exatamente as tabelas de Kleene do padrão SQL.
- `IPredicate<T>.Evaluate` devolve `SqlBool`. O `WHERE`, o `CASE WHEN` e os grupos mantêm só o que é `TRUE`.
- Coluna nula ou ausente, comparação com `NULL` literal, `IN` com `NULL` na lista e `BETWEEN` com limite nulo
  produzem `UNKNOWN` (e não `FALSE`), também quando negados. `IS [NOT] NULL`, `Filter` e `EXISTS` nunca são `UNKNOWN`.
- `PredicateCombiner` respeita a precedência: um `And` se liga ao último termo do `Or` em construção.
  `Where(a).Or(b).And(c)` = `a OR (b AND c)`. Grupos explícitos (`AndGroup`, `OrGroup`...) continuam valendo.

## Consequências

- **Quebra de comportamento** em duas situações: `AndNotGroup`/`OrNotGroup` sobre colunas nulas (as linhas com
  nulo agora saem) e cadeias que misturam `Or` seguido de `And` sem grupo (agora seguem o SQL).
- O texto de `ToString()` passa a ter o mesmo significado que o resultado.
- `tests/FluentQuery.ParityTests` compara 46 cláusulas `WHERE` com o SQLite. Duas mutações deliberadas (voltar o `NOT`
  para dois valores e desligar a precedência) derrubaram 11 desses casos, o que mostra que a bateria discrimina.

## Alternativas descartadas

- `bool?` em vez de `SqlBool`: os operadores `&` e `|` de `bool?` já seguem Kleene, mas `!` e o curto-circuito ficam
  confusos (`if (x == true)` por toda parte) e o tipo não documenta a intenção.
- Manter a dobra da esquerda e só colocar parênteses no `ToString()`: o texto ficaria correto, mas a API continuaria
  surpreendendo quem conhece SQL.
