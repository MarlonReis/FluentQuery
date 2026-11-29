# FluentQuery

Consultas fluentes em memória com semântica de SQL sobre coleções .NET.

```csharp
var resultado = funcionarios.AsQuery()
    .Where(f => f.Departamento.Nome).EqualTo("TI")      // caminho null-safe: sem NullReferenceException
    .And(f => f.Salario).Between(5000m, 9000m)
    .OrderByDescending(f => f.Salario, NullOrdering.Last)
    .Take(10);
// SQL: SELECT * FROM funcionarios WHERE departamento.nome = 'TI' AND salario BETWEEN 5000 AND 9000
//      ORDER BY salario DESC NULLS LAST FETCH FIRST 10 ROWS ONLY
```

Status: em desenvolvimento (Fases 0 a 4 de 7 concluídas). Plano, decisões e progresso em `docs/`; regras de NULL em [`docs/semantica-null.md`](docs/semantica-null.md) e mapa dos recursos SQL em [`docs/cobertura-sql.md`](docs/cobertura-sql.md).

## DML funcional

```csharp
var r = funcionarios.AsQuery().Update(
    f => f with { Salario = f.Salario * 1.1m },
    w => w.Where(f => f.Departamento.Nome).EqualTo("TI"));   // só TRUE atualiza; UNKNOWN não
// r.Rows: nova tabela (a lista original não muda); r.Updated: pares OLD/NEW (RETURNING)
```

`Insert`, `Delete`, `Truncate`, `Upsert` (`ON CONFLICT`), `InsertOrIgnore` e `Merge(...).When...().Execute()` seguem o
mesmo modelo. Para alterar a própria lista, use o pacote opcional `FluentQuery.InPlace` (`UpdateInPlace`, `DeleteInPlace`...).

## Build

```bash
dotnet build -warnaserror
dotnet test
```
