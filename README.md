# FluentQuery

Consultas fluentes em memória com a semântica do SQL sobre coleções .NET: `NULL` com lógica de três valores,
caminhos null-safe, `GROUP BY` com `ROLLUP`/`CUBE`, junções, janelas com `ROWS`/`RANGE`/`GROUPS`, CTE recursiva,
`PIVOT` e DML funcional (`INSERT`, `UPDATE`, `DELETE`, `UPSERT`, `MERGE`). O pacote principal depende só da BCL.

```csharp
var resultado = funcionarios.AsQuery()
    .Where(f => f.Departamento!.Nome).EqualTo("TI")      // caminho null-safe: sem NullReferenceException
    .And(f => f.Salario).Between(5000m, 9000m)
    .OrderByDescending(f => f.Salario, NullOrdering.Last)
    .Take(10);
// SQL: SELECT * FROM funcionarios WHERE departamento.nome = 'TI' AND salario BETWEEN 5000 AND 9000
//      ORDER BY salario DESC NULLS LAST FETCH FIRST 10 ROWS ONLY
```

## Instalação

```bash
dotnet add package FluentQuery                                   # núcleo, já com os analisadores FQ0001–FQ0004
dotnet add package FluentQuery.InPlace                           # opcional: DML que altera a própria lista
dotnet add package FluentQuery.Xml                               # opcional: consultas sobre documentos XML
dotnet add package FluentQuery.Json                              # opcional: FROM sobre JSON e JSON Lines
dotnet add package FluentQuery.Csv                               # opcional: FROM sobre CSV e ToCsv
dotnet add package FluentQuery.Extensions.DependencyInjection    # opcional: services.AddFluentQuery()
```

Alvos: .NET 8, 9 e 10. Compatível com trimming e Native AOT ([detalhes](docs/aot.md)).

## Por que usar

- **O mesmo resultado do banco.** Cada recurso tem testes de paridade que rodam a mesma consulta no SQLite e
  comparam linha a linha. `WHERE` só aceita `TRUE`, `NULL = NULL` é `UNKNOWN`, `SUM` de nada é `NULL`, `AND` tem
  precedência sobre `OR`.
- **Sem `NullReferenceException`.** `f => f.Departamento!.Gerente!.Nome` vale `NULL` quando qualquer objeto do
  caminho é nulo.
- **Imutável e adiada.** Cada método devolve uma consulta nova; nada roda até a enumeração.
- **Documentada no IntelliSense.** Todo tipo e método público tem descrição em português, o SQL equivalente e um
  exemplo que é compilado e executado nos testes.
- **Materialização em qualquer coleção .NET.** `ToSet`, `ToMap`, `ToFrozenMap`, `ToLookup`, `ToPriorityQueue`,
  `ToChannel`... com política de duplicatas, COLLATE e coleções novas por `ICollectionMaterializer`.
- **Analisadores incluídos.** Avisos para predicados C# que ignoram `NULL` (FQ0001), `EqualTo(null)` (FQ0002) e
  resultados descartados (FQ0003), e uma sugestão (FQ0004) para trocar `new HashSet<T>(q)` ou
  `q.ToList().ToDictionary(...)` por `ToSet()` e `ToMap(...)`, com correção automática.

## Exemplos rápidos

```csharp
// GROUP BY com HAVING
var porDepto = q.GroupBy(f => f.Departamento?.Nome)
    .Having(g => g.Count() > 1)
    .Select(g => new { Depto = g.Key, Media = g.Average(f => f.Salario) })
    .ToList();

// Janela: ranking por departamento
var ranking = q.WithRank(f => f.Salario, partitionBy: f => f.Departamento?.Nome, descending: true).ToList();

// DML funcional: a lista original não muda
var r = q.Update(f => f with { Salario = f.Salario * 1.1m },
                 w => w.Where(f => f.Departamento!.Nome).EqualTo("TI"));   // só TRUE atualiza; UNKNOWN não
var novaTabela = r.Rows;
var antesDepois = r.Updated;    // pares OLD/NEW, como RETURNING
```

```csharp
using FluentQuery.Csv;
using FluentQuery.Json;

// FROM sobre um documento: JSON em streaming e CSV RFC 4180, ambos compatíveis com Native AOT
var recife = JsonQuery.FromJson(lojasJson).As(ContextoJson.Default.Loja).FromArray("$.dados.itens")
    .Where(l => l.Cidade).EqualTo("Recife").ToList();
var semDesconto = CsvQuery.FromCsv(vendasCsv).As(r => (Loja: r["loja"], Desconto: r.Get<decimal?>("desconto")))
    .Where(v => v.Desconto).IsNull().Count();
```

```csharp
using System.Collections.Frozen;

// Materialização direta na coleção certa, com as regras do SQL para chaves (ADR 0019)
var porId = q.ToFrozenMap(f => f.Id);                                         // índice somente leitura, busca O(1)
var cargos = q.Select(f => f.Cargo).ToSet();                                   // SELECT DISTINCT (um NULL só)
var porDepto = q.ToLookup(f => f.Departamento?.Nome);                          // GROUP BY, com o grupo NULL
var porEmail = q.Where(f => f.Email).IsNotNull().ToMap(f => f.Email!, DuplicateKeyPolicy.KeepFirst);   // INSERT OR IGNORE
```

Chave repetida lança `DuplicateKeyException` (SQLSTATE 23505) com a linha e a chave; chave nula, `NullKeyException`
(23502). Há também filas, pilhas, `PriorityQueue` com `NULLS LAST`, coleções imutáveis e concorrentes,
`ToAsyncEnumerable` e `ToChannel`. O [cookbook](docs/cookbook.md#escolhendo-a-coleção-certa) ajuda a escolher.

`Insert`, `Delete`, `Truncate`, `Upsert` (`ON CONFLICT`), `InsertOrIgnore` e `Merge(...).When...().Execute()` seguem o
mesmo modelo. Para alterar a própria lista, use `FluentQuery.InPlace` (`UpdateInPlace`, `DeleteInPlace`...).

## Documentação

| Documento | Conteúdo |
| --- | --- |
| [Guia](docs/guia.md) | A biblioteca do zero, na ordem em que um `SELECT` é escrito |
| [Cookbook](docs/cookbook.md) | Receitas: top N por grupo, paginação estável, subtotais, PIVOT, organograma, sincronização |
| [Semântica de NULL](docs/semantica-null.md) | Tabela de cada operador com `NULL`, conferida contra o SQLite |
| [Cobertura SQL](docs/cobertura-sql.md) | Mapa de cada recurso SQL para a API |
| [Arquitetura](docs/arquitetura.md) | Pacotes, fontes de dados, regras de dependência e onde está cada decisão |
| [Trimming e Native AOT](docs/aot.md) | O que funciona sem configuração e o que exige atenção |
| [Estudo](docs/estudo/README.md) | Como a biblioteca funciona por dentro |
| [Relatório final](docs/relatorio-final.md) | Métricas, entregas por fase e o que ficou para depois |
| [SOLID](docs/SOLID.md) | Princípios de design e os testes que os verificam |
| [ADRs](docs/adr/) | Decisões de arquitetura |
| [CHANGELOG](CHANGELOG.md) | Mudanças por versão |

A referência da API é gerada com DocFX: `docfx docs/docfx.json --serve`.

## Desenvolvimento

```bash
dotnet build -warnaserror
dotnet test
```

| Projeto de teste | O que verifica |
| --- | --- |
| `FluentQuery.Tests` | Comportamento da API |
| `FluentQuery.Json.Tests`, `FluentQuery.Csv.Tests` | Leitura, mapeamento e escrita: unidade, propriedade (FsCheck), segurança e concorrência |
| `FluentQuery.ParityTests` | Mesmo resultado que o SQLite para cada recurso, inclusive sobre CSV carregado e `json_each` |
| `FluentQuery.ArchitectureTests` | Regras SOLID e de dependência |
| `FluentQuery.DocTests` | Todos os exemplos dos XML docs e dos blocos `csharp` em Markdown compilam e rodam |
| `FluentQuery.Analyzers.Tests` | Diagnósticos e correções FQ0001–FQ0004 e resolução de sobrecargas |
| `FluentQuery.AotSmoke` | Binário Native AOT que exercita a API (no CI) |

Benchmarks contra LINQ, System.Text.Json e CsvHelper: `dotnet run -c Release -f net8.0 --project benchmarks/FluentQuery.Benchmarks -- --budget`.
Testes de mutação: `dotnet tool restore && dotnet stryker --config-file stryker-config.json` (núcleo),
`stryker-config.json.json` (JSON) e `stryker-config.csv.json` (CSV).

Nos arquivos Markdown, blocos `csharp` são compilados pelos doc-tests; use `cs` para trechos ilustrativos.

## Segurança e licença

Vulnerabilidades: veja [SECURITY.md](SECURITY.md). Licença: [MIT](LICENSE).
