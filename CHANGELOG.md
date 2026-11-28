# Changelog

Formato: [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/). Versionamento: [SemVer](https://semver.org/lang/pt-BR/).

## [Não lançado]

### Fase 1: arquitetura e SOLID

#### Adicionado
- `FluentQueryOptions` (compilador de expressões, `TimeProvider`, timeout de Regex) e `Query.From(source, options)` / `AsQuery(options)`.
- `IExpressionCompiler`, `NullSafeExpressionCompiler` e `CachingExpressionCompiler` (cache por igualdade estrutural, thread-safe).
- Pontos de extensão: `IColumnAccessor<T,TProp>`, `IValueOperator<TProp>`, `IAggregator`/`IAccumulator` + `Aggregators`,
  `IWindowFunction<T,TResult>` + `WindowFunctions` + `WindowPartition<T>`, `Query<T>.Aggregate(...)`, `Query<T>.WithWindow(...)`.
- `Query<T>.ToString()` descreve a consulta em SQL; `[DebuggerDisplay]` em `Query<T>`, `Condition`, `GroupedQuery`, `CaseExpression`.
- `IQueryFactory`/`QueryFactory` e o pacote `FluentQuery.Extensions.DependencyInjection` com `services.AddFluentQuery()`.
- `Maybe<T>.Select`, `ToNullable()`, `OrNull()`; `DefaultIfEmpty(T)`.
- Projeto `tests/FluentQuery.ArchitectureTests` (20 testes) e `docs/SOLID.md`. Total: 147 testes; cobertura 96,9% das linhas e 91,4% dos ramos.

#### Alterado
- **Quebra:** JOINs externos recebem o lado opcional como `Maybe<T>`; `WithLag`/`WithLead` devolvem `Maybe<TValue>` e aceitam
  `defaultValue`; `CaseExpression.End()` devolve `Maybe<TResult>` (ADR 0004).
- **Quebra:** `Union`/`Intersect`/`Except` recebem o comparador como parâmetro opcional; textos comparam de forma ordinal.
- `InThePast`/`InTheFuture` usam o `TimeProvider` das opções e comparam em UTC.
- `Matches` usa `FluentQueryOptions.RegexTimeout`.
- Consultas derivadas (Select, JOIN, GROUP BY, janelas, conjuntos) herdam as opções da original.

#### Corrigido
- `CaseExpression.Else` devolvia o ELSE quando o ramo escolhido tinha valor nulo.
- `MemberPath` não era cacheado (item 7.2) e `Coalesce` compilava as expressões a cada chamada (S16).

### Fase 0: base do repositório

### Adicionado
- Solução estruturada (`src/`, `tests/`, `docs/`), build central (`Directory.Build.props`, `Directory.Packages.props`),
  `.editorconfig` com analisadores como erro.
- Núcleo reconstruído: `Query<T>`, `Condition<T,TProp>`, `ICondition<T, out TProp>`, `Maybe<T>`, `MemberPath`
  (inclui métodos de extensão null-safe), `Query.From`, `Query.FromItem`, `AsQuery`, `Flatten`.
- `Like`/`ILike` com `ESCAPE`, sem Regex (imune a ReDoS); `StartsWith`, `EndsWith`, `Contains`, `EqualToIgnoreCase`.
- `ThenBy`/`ThenByDescending` em `Query<T>` e `GroupedQuery`; `OrderBy` aceita `IComparer<TKey>` (COLLATE).
- Pacote `FluentQuery.Xml` com `XmlQuery.FromXml(xml).As<T>().FromItem()` e leitura XML segura (anti-XXE).
- 98 testes xUnit (cobertura: 97,7% das linhas, 94,2% dos ramos).

### Alterado
- **Quebra:** entrada XML agora é `XmlQuery.FromXml` (era `Query.FromXml`). Ver ADR 0002.
- **Quebra:** `GroupedQuery.OrderBy` substitui a ordenação anterior; para acumular use `ThenBy`.
- **Quebra:** `GroupedQuery.ToList()` devolve `IReadOnlyList<...>` (era `List<...>`).
- Extensões de texto, booleanas e de data passam a estender `ICondition<T, TProp>`.

### Corrigido
- JOIN com chave composta contendo nulo não casa mais; chaves avaliadas uma vez; `CrossJoin` lê o lado direito uma vez.
- `Sum`/`Average` lançam `OverflowException` em vez de estourar em silêncio.
- `GroupedQuery.Skip`/`Take` respeitam a ordem das chamadas e rejeitam negativos.
- `WhereExists` e afins validam argumentos na construção.
- `Matches` com timeout de Regex.
