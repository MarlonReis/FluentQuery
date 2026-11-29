# ADR 0020: materialização em coleções (AOT, desempenho, mutação e documentação)

- Status: aceito (materialização, Fase 8)
- Data: 2026-11-29

## Contexto

As Fases 1 a 7 ([ADR 0019](0019-materializacao-em-colecoes.md)) entregaram os `ToX()`, as regras de chave, o
assíncrono e o FQ0004. Faltava ligar a materialização às garantias do resto da biblioteca: Native AOT, orçamento de
desempenho, testes de mutação e documentação compilada.

## Decisões

### 1. Native AOT: uma seção de coleções no AotSmoke

O `FluentQuery.AotSmoke` passa a materializar em conjuntos (comum, congelado, imutável ordenado), mapas (comum,
congelado com comparador, ordenado com `KeepLast`, concorrente), `ToLookup` com a chave `NULL`, `ToMultiMap`,
`ToPriorityQueue` com `NULLS LAST`, pilha, `ImmutableArray`, `ToChannel` e `ToAsyncEnumerable`, e confere a
`DuplicateKeyException` (SQLSTATE, chave e linha). Os genéricos aparecem com tipos de valor e de referência, que é
onde o AOT gera código diferente. Publicado com `-warnaserror` (sem aviso de trimming) e executado: tudo confere.

### 2. Orçamento de desempenho contra a BCL

`benchmarks/FluentQuery.Benchmarks/Colecoes.cs` compara, com 10 mil linhas:

| Par | Linha de base | Razão medida | Orçamento |
|---|---|---|---|
| `ToSet` | `Select(...).ToHashSet()` | 1,00 | 1,5 |
| `ToMap` | `ToDictionary(...)` | 1,05 | 1,6 |
| `ToFrozenMap` | `ToFrozenDictionary(...)` | 0,99 | 1,5 |

Os pares são conferidos (mesmo resultado) antes de medir, como os demais. O primeiro benchmark mudou duas coisas:

- **`ToSet` não pré-aloca pela contagem de linhas.** Com 50 valores distintos em 10 mil linhas, a pré-alocação
  gastava 158 KB contra 2,8 KB do `ToHashSet` e era 1,7 vez mais lenta. A contagem de linhas não diz nada sobre a de
  valores distintos. Listas, filas, pilhas e dicionários continuam pré-alocando: ali cada linha vira um elemento.
- **`TryAdd` direto no `Dictionary`.** Pela interface `IDictionary`, o `TryAdd` é uma extensão que faz `ContainsKey`
  e `Add` (duas buscas). O `KeyedMaterializer` testa uma vez se o alvo é um `Dictionary` e usa o `TryAdd` dele:
  `ToMap` foi de 1,22 para 1,05 e `ToFrozenMap`, de 1,33 para 0,99.

### 3. Mutação

Stryker 4.4 (SDK 8, net8.0) sobre os arquivos da materialização (`Materialization/`, `Internal/Materialization/`, `Query.Materialize.cs`,
as duas exceções e `FluentQueryOptions`), com os testes de unidade e de paridade. Meta de 80%, como o resto do
núcleo. Resultado: **81,25%** (115 mortos e 2 por tempo esgotado, de 144 testados).

Dos 27 sobreviventes, 23 são equivalentes: só mudam desempenho, não resultado. São a capacidade pré-alocada
(`CountHint ?? 0` trocado por `0`, `Math.Max` por `Math.Min`), o atalho do `TryAdd` no `Dictionary`, o
`MoveToImmutable` do `ImmutableArray`, o `checked` do buffer, as opções do canal que repetem o padrão da BCL
(`FullMode.Wait`, `SingleWriter`) e o `ConfigureAwait`. Também é equivalente a validação da capacidade do
`ToChannel`, porque a BCL lança a mesma exceção. Os outros 4 eram lacunas reais e ganharam testes em
`InternalsTests` depois da medição: `KeyText` com chave nula e no limite de 64 caracteres, `NullAwareComparer` com
dois nulos e o `Dispose` da fonte em `ToAsyncEnumerable`. A pontuação não foi medida de novo depois desses testes.

### 4. Testes que compilam com o SDK 8

O `global.json` aceita o SDK 8. Com o C# 12, `Assert.Equal(["a", "b"], colecao)` escolhe o tipo da coleção como
alvo da expressão de coleção, e `ReadOnlyCollection<T>` ou `SortedDictionary.KeyCollection` não têm construtor sem
parâmetros nem `Add`. O SDK 10 escolhe outra sobrecarga e compila. Os três testes passaram a usar `new[] { ... }`;
o build da solução com o SDK 8 fica verde de novo (é o que o Stryker usa).

### 5. Documentação

- README: um exemplo de materialização e o FQ0004 na lista de analisadores.
- Cookbook: "Escolhendo a coleção certa", com a tabela de uso e complexidade, exemplos e um `ICollectionMaterializer`
  próprio.
- `docs/estudo/06-materializacao.md`: o ponto único `To`, o `KeyedMaterializer`, nulos e o assíncrono.
- `cobertura-sql.md`: a tabela `DISTINCT`/`UNIQUE`/`INSERT OR IGNORE`/`GROUP BY` e a paridade com o SQLite.
- `arquitetura.md`: a seção de materialização e a regra "só o framework compartilhado".

Todos os blocos `csharp` são compilados e executados pelos doc-tests.

## Consequências

- Uma regressão de desempenho nas coleções mais usadas quebra o `--budget`.
- O AotSmoke cobre a materialização nas três plataformas do CI.
