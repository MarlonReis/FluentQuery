# Changelog

Formato: [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/). Versionamento: [SemVer](https://semver.org/lang/pt-BR/).

## [Não lançado]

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
