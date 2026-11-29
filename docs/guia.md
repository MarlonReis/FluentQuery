# Guia do FluentQuery

Este guia apresenta a biblioteca do zero, na ordem em que um `SELECT` é escrito. Todos os blocos `csharp`
deste arquivo são compilados e executados pelos doc-tests (`tests/FluentQuery.DocTests`) sobre um conjunto de
dados de exemplo: `funcionarios` (lista de `Funcionario`), `q` (a consulta sobre ela), `vendas`, `estoque`,
`entrada`, `pedidos`, `lotacoes` e `departamentos`. Blocos marcados como `cs` são trechos ilustrativos e não são
compilados.

## 1. Instalação

```bash
dotnet add package FluentQuery
dotnet add package FluentQuery.InPlace                                  # opcional: DML que altera a própria lista
dotnet add package FluentQuery.Xml                                      # opcional: consultas sobre documentos XML
dotnet add package FluentQuery.Extensions.DependencyInjection           # opcional: AddFluentQuery()
```

O pacote principal não tem dependências além da BCL e já traz os analisadores FQ0001 a FQ0003 (seção 12).

## 2. A primeira consulta

```csharp
var ti = funcionarios.AsQuery()                       // FROM funcionarios
    .Where(f => f.Departamento!.Nome).EqualTo("TI")   // WHERE Departamento.Nome = 'TI'
    .OrderBy(f => f.Nome)                             // ORDER BY Nome
    .Select(f => f.Nome)                              // SELECT Nome
    .ToList();

var sql = funcionarios.AsQuery().Where(f => f.Idade).GreaterThan(30).ToString();
// "SELECT * FROM Funcionario WHERE Idade > 30"
```

Três ideias guiam a API:

1. **Imutável e adiada.** Cada método devolve uma consulta nova; nada roda até você enumerar (`ToList`, `foreach`,
   `Count`...). A mesma consulta pode ser reutilizada e compartilhada entre threads.
2. **Colunas, não predicados.** `Where(f => f.Coluna)` escolhe a coluna; o operador vem depois
   (`EqualTo`, `Between`, `In`, `Like`, `IsNull`...). Para um predicado C# livre, use `Filter`.
3. **Semântica de SQL.** `NULL` segue a lógica de três valores, `AND` tem precedência sobre `OR`, `SUM` de nada é
   `NULL`. As regras estão em [semantica-null.md](semantica-null.md).

## 3. WHERE

### Caminhos null-safe

`f => f.Departamento!.Gerente!.Nome` nunca lança `NullReferenceException`: se qualquer objeto do caminho é nulo,
a coluna vale `NULL`. O `!` só silencia o aviso de nulabilidade do compilador.

```csharp
var semGerente = q.Where(f => f.Departamento!.Gerente!.Nome).IsNull().Count();   // Carla (sem departamento) e o RH
```

### Operadores

```csharp
var r1 = q.Where(f => f.Salario).Between(5000m, 8000m);                  // BETWEEN
var r2 = q.Where(f => f.Cargo).In("Gerente", "Analista");                // IN
var r3 = q.Where(f => f.Nome).Like("A%");                                // LIKE
var r4 = q.Where(f => f.Nome).ILike("%a");                               // ILIKE (sem diferenciar caixa)
var r5 = q.Where(f => f.Salario).IsDistinctFrom(5000m);                  // IS DISTINCT FROM (NULL conta como valor)
var r6 = q.Where(f => f.GerenteId).EqualToColumn(f => f.DepartamentoId); // compara duas colunas
var r7 = q.Where(f => f.Ativo).IsTrue();                                 // IS TRUE
var r8 = q.Where(f => f.Idade >= 18).IsTrue();                           // expressão C# como coluna booleana
```

### AND, OR e grupos

`AND` liga mais forte que `OR`, como no SQL. Para outra ordem, use grupos:

```csharp
// WHERE Cargo = 'Gerente' OR Cargo = 'Analista' AND Idade < 30   →   Gerente OR (Analista AND Idade < 30)
var a = q.Where(f => f.Cargo).EqualTo("Gerente").Or(f => f.Cargo).EqualTo("Analista").And(f => f.Idade).LessThan(30);

// WHERE (Cargo = 'Gerente' OR Cargo = 'Analista') AND Idade < 30
var b = q.AndGroup(g => g.Where(f => f.Cargo).EqualTo("Gerente").Or(f => f.Cargo).EqualTo("Analista"))
    .And(f => f.Idade).LessThan(30);

// WHERE NOT (Salario > 6000): salários NULL continuam de fora (NOT UNKNOWN = UNKNOWN)
var c = q.AndNotGroup(g => g.Where(f => f.Salario).GreaterThan(6000m));
```

### Subconsultas

```csharp
var gestores = q.WhereExists(g => funcionarios.Where(f => f.GerenteId == g.Id));                 // EXISTS
var acimaDoRh = q.Where(f => f.Salario).All(SqlComparison.GreaterThan,
    funcionarios.Where(f => f.Departamento == departamentos[1]).Select(f => f.Salario));          // > ALL (SELECT ...)
```

## 4. ORDER BY e paginação

```csharp
var pagina = q.OrderByDescending(f => f.Salario, NullOrdering.Last)   // NULLS LAST explícito
    .ThenBy(f => f.Nome)
    .Skip(2).Take(2)                                                  // OFFSET 2 FETCH NEXT 2
    .ToList();

var podio = q.OrderByDescending(f => f.Salario, NullOrdering.Last).TakeWithTies(3).ToList();   // WITH TIES
```

O padrão é o do PostgreSQL: nulos são o **maior** valor (por último no `ASC`, primeiro no `DESC`).
`NullOrdering.SqlServer` reproduz SQL Server, SQLite e MySQL.

## 5. Projeções e funções escalares

```csharp
using static FluentQuery.Functions.SqlFunctions;

var linhas = q.Where(f => Upper(Trim(f.Nome))).EqualTo("ANA")
    .Select(f => new { f.Nome, Contato = Coalesce(f.Email, "(sem e-mail)"), Ano = Extract(DatePart.Year, f.Admissao) })
    .ToList();
```

As 34 funções de `SqlFunctions` propagam `NULL` como o SQL e funcionam dentro de `Where`.

## 6. Agregações e GROUP BY

```csharp
decimal? folha = q.Sum(f => f.Salario);                 // NULL quando não há o que somar
decimal folhaOuZero = q.SumOrZero(f => f.Salario);      // COALESCE(SUM(...), 0)
var mediana = q.Aggregate(f => f.Salario, Aggregators.Median<decimal>());
var tiFolha = q.Aggregate(f => f.Salario, Aggregators.Sum<decimal>(), w => w.Where(f => f.Departamento!.Nome).EqualTo("TI"));   // FILTER

var porCargo = q.GroupBy(f => f.Cargo)
    .Having(g => g.Count() > 1)
    .Select(g => new { Cargo = g.Key, Pessoas = g.Count(), Media = g.AggregateWith(f => f.Salario, Aggregators.Average<decimal>()) })
    .ToList();

var subtotais = vendas.Rollup(v => v.Loja, v => v.Ano).ToList();   // ROLLUP, CUBE e GROUPING SETS
```

## 7. Junções

O lado que pode faltar chega como `Maybe<T>`, inclusive para structs:

```csharp
var salas = q.LeftJoin(lotacoes, f => f.DepartamentoId, l => l.DepartamentoId,
    (f, l) => (f.Nome, Sala: l.HasValue ? l.Value.Sala : "(sem sala)")).ToList();

var usando = q.InnerJoinUsing(lotacoes, (f, l) => (f.Nome, l.Sala), nameof(Funcionario.DepartamentoId)).ToList();
var top2 = pedidos.CrossApply(p => p.Itens.AsQuery().OrderByDescending(i => i.Valor).Take(2), (p, i) => (p.Id, i.Produto)).ToList();
```

Chaves `NULL` nunca casam, como no SQL.

## 8. Conjuntos e CTE recursiva

```csharp
var idades = q.Select(f => f.Idade).IntersectAll([31, 31, 50]).ToList();   // INTERSECT ALL

var equipeDaAna = Query.WithRecursive(
    funcionarios.Where(f => f.Id == 1),
    nivel => nivel.InnerJoin(funcionarios, chefe => (int?)chefe.Id, f => f.GerenteId, (chefe, f) => f)).ToList();
```

## 9. Janelas

```csharp
var ranking = q.WithRank(f => f.Salario, partitionBy: f => f.Departamento?.Nome, descending: true).ToList();
var movel = vendas.WithAggregate(v => v.Valor, Aggregators.Average<decimal>(), v => v.Dia,
    WindowFrame.Rows(FrameBound.Preceding(2), FrameBound.CurrentRow)).ToList();   // média móvel de 3 linhas
var anterior = vendas.WithLag(v => v.Dia, v => v.Valor, partitionBy: v => v.Loja).ToList();
```

Frames `ROWS`, `RANGE` e `GROUPS`, `EXCLUDE` e janelas nomeadas (`WindowSpec`) estão em [cobertura-sql.md](cobertura-sql.md).

## 10. DML funcional

Comandos DML devolvem uma tabela **nova** e as linhas afetadas (`RETURNING`); a lista original não muda.

```csharp
var r = estoque.AsQuery().Update(i => i with { Quantidade = 0 }, w => w.Where(i => i.Sku).EqualTo("A1"));
var novaTabela = r.Rows;          // A1 zerado
var mudancas = r.Updated;         // pares Old/New

var sincronizado = estoque.AsQuery()
    .Merge(entrada, e => e.Sku, n => n.Sku)
    .WhenMatchedUpdate((e, n) => e with { Quantidade = n.Quantidade })
    .WhenNotMatchedInsert(n => n)
    .WhenNotMatchedBySourceDelete()
    .Execute();
```

Para alterar a própria lista, o pacote `FluentQuery.InPlace` oferece `UpdateInPlace`, `DeleteInPlace`,
`UpsertInPlace`, `MergeInPlace` e outros, com a mesma semântica.

## 11. Opções, injeção de dependência e XML

```csharp
using Microsoft.Extensions.DependencyInjection;
using FluentQuery.Xml;

var opcoes = new FluentQueryOptions { TimeProvider = new RelogioFixo(), RegexTimeout = TimeSpan.FromMilliseconds(200) };
var admitidos = Query.From(funcionarios, opcoes).Where(f => f.Admissao).InThePast().Count();

var queries = new ServiceCollection().AddFluentQuery(opcoes).BuildServiceProvider().GetRequiredService<IQueryFactory>();
var nota = XmlQuery.FromXml(notaXml).As<Nota>().FromItem().Single();
```

`TimeProvider` torna testáveis as condições relativas a "agora"; `RegexTimeout` limita `Matches` e `SimilarTo`.

## 12. Analisadores

| Regra | Aviso | Correção automática |
|---|---|---|
| FQ0001 | `Where(f => f.Idade > 18)` passa uma expressão booleana como coluna e falta o operador | troca por `Filter(...)` |
| FQ0002 | `EqualTo(null)` nunca seleciona linhas (`= NULL` é `UNKNOWN`) | troca por `IsNull()` / `IsNotNull()` |
| FQ0003 | o resultado de uma consulta ou de um DML funcional é descartado | (nenhuma: atribua o resultado) |

Os métodos públicos são marcados com `[Pure]`, então o CA1806 do .NET e as IDEs também apontam resultados ignorados.

## 13. Extensibilidade

Novos operadores (`IValueOperator<T>`), colunas calculadas (`IColumnAccessor<T, TProp>`), agregações
(`IAggregator<TValue, TResult>`) e funções de janela (`IWindowFunction<T, TResult>`) entram sem alterar a biblioteca:

```csharp
var produto = q.Aggregate(f => f.Idade, new ProdutoDasIdades());

public sealed class ProdutoDasIdades : IAggregator<int, long>
{
    public IAccumulator<int, long> CreateAccumulator() => new Acumulador();

    private sealed class Acumulador : IAccumulator<int, long>
    {
        public long Result { get; private set; } = 1;

        public void Add(int value) => Result *= value;
    }
}
```

Receitas prontas estão no [cookbook](cookbook.md); o funcionamento interno, em [estudo/](estudo/README.md).
