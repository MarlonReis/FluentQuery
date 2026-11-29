# ADR 0019: materialização em coleções do .NET

- Status: aceito (materialização, Fase 1)
- Data: 2026-11-29

## Contexto

`Query<T>` é `IEnumerable<T>` e toda materialização vinha do LINQ (`ToList`, `ToDictionary`, `ToHashSet`), sem
semântica própria para chave duplicada ou nula e sem o COLLATE da consulta. A missão pede operações terminais para
todas as coleções do .NET, com nomes amigáveis (`ToSet`, `ToMap`, `ToQueue`...), abertas para coleções novas sem
editar código existente. O plano aprovado ("FluentQuery: plano de materialização em coleções") fixou as decisões
D1 a D14, registradas aqui.

## O que é BCL

O núcleo só pode depender do framework compartilhado (`Microsoft.NETCore.App`). Conferido nos pacotes de referência
8.0.34 e 10.0.15:

| Recurso | Assembly | net8 | net9 | net10 |
| --- | --- | --- | --- | --- |
| `ImmutableArray`, `ImmutableList`, `ImmutableHashSet`, `ImmutableSortedSet`, `ImmutableDictionary`, `ImmutableQueue`, `ImmutableStack` | System.Collections.Immutable | sim | sim | sim |
| `FrozenSet`, `FrozenDictionary` | System.Collections.Immutable | sim | sim | sim |
| `Channel<T>` | System.Threading.Channels | sim | sim | sim |
| `ObservableCollection<T>`, `ReadOnlyDictionary` | System.ObjectModel | sim | sim | sim |
| `ConcurrentDictionary`, `ConcurrentQueue`, `ConcurrentStack`, `ConcurrentBag` | System.Collections.Concurrent | sim | sim | sim |
| `PriorityQueue`, `SortedSet`, `SortedDictionary`, `SortedList`, `LinkedList`, `BitArray` | System.Collections | sim | sim | sim |
| `OrderedDictionary<TKey, TValue>` | System.Collections | não | sim | sim |
| `System.Linq.AsyncEnumerable` | System.Linq.AsyncEnumerable | não | não | sim |

O teste `Core_ReferencesOnlyAssembliesOfTheSharedFramework` garante a regra de forma mais forte que a antiga (nome
começando com `System`): cada assembly referenciado pelo núcleo tem de existir na pasta do runtime em execução, nos
três alvos.

## Decisões

### D1. No núcleo

A API fica em `FluentQuery`, namespace `FluentQuery`. Nenhuma coleção exige pacote: um pacote separado só
espalharia a semântica de chaves por dois lugares.

### Ponto de extensão (princípio O)

- `ICollectionMaterializer<in T, out TCollection>` monta a coleção a partir das linhas, enumeradas uma vez.
- `Query<T>.To(materializer)` é o único ponto que executa a consulta: chama `AsEnumerable()` uma vez e entrega o
  `MaterializationContext`.
- `MaterializationContext` (`readonly record struct`) leva `CountHint`, a contagem conhecida sem enumerar
  (`TryGetNonEnumeratedCount`: lista ordenada, projeção sobre lista), e `Collation`. `EqualityFor<TKey>` e
  `OrderFor<TKey>` resolvem o comparador: o informado; senão o COLLATE para `string`; senão o padrão do tipo.
- Cada `ToX()` é uma extensão que escolhe um materializador `internal`. Uma coleção nova = um materializador e uma
  extensão novos. Quem usa a biblioteca faz o mesmo com `query.To(meuMaterializador)`.
- O `CancellationToken` previsto no desenho saiu do contexto: só o streaming (Fase 6) cancela, e ele recebe o token
  no próprio método.

### D3. Chave duplicada

- Padrão `DuplicateKeyPolicy.Throw`: `DuplicateKeyException`, SQLSTATE `23505` (*unique violation*), derivada de
  `FluentQueryException`. `KeepFirst` equivale a `DISTINCT ON`/`ON CONFLICT DO NOTHING`; `KeepLast`, a
  `ON CONFLICT DO UPDATE`.
- `KeyText` é a chave em texto seguro: cultura invariante, caracteres de controle e surrogates escapados (`\u000A`),
  no máximo 64 caracteres com reticências. A exceção não guarda o objeto da chave. Escapar surrogates evita cortar
  um par ao meio e impede que um texto manipulado altere o terminal ou o log.
- Diferente dos pacotes de formato, que nunca põem o valor lido na mensagem: a chave é o que o usuário precisa
  para achar a linha, e o limite de 64 caracteres segura o vazamento. A base `FluentQueryException` documenta a
  exceção.
- `RowNumber` diz a posição da linha que repetiu a chave, na ordem da consulta.

### D4. Chave nula

Mapas e `ToMultiMap` lançam `NullKeyException`, SQLSTATE `23502` (*not null violation*), com `RowNumber`.
`ToLookup` agrupa os `NULL`, como o `GROUP BY`. Conjuntos guardam um `NULL`, como o `DISTINCT`. Não há
`NullKeyPolicy`: para descartar, `.Where(chave).IsNotNull()` antes.

### D5. COLLATE da consulta

`FluentQueryOptions.Collation` (`StringComparer`, padrão `Ordinal`, nulo rejeitado). Nesta missão só a
materialização o usa. Aplicá-lo a `ORDER BY`, `DISTINCT` e `GROUP BY` mudaria resultados de quem não pediu e fica
para um ADR próprio.

### D2, D6 a D14

Registradas aqui e implementadas nas fases seguintes:

- D2: `ToList`/`ToArray` sobre `Query<T>` são nossos e ganham do LINQ por serem mais específicos; mesmos tipos de retorno.
- D6: retornos concretos, como no LINQ; `ToLookup` devolve `ILookup`; `ToMultiMap`, `Dictionary<TKey, IReadOnlyList<TValue>>`.
- D7: nulos na `PriorityQueue` seguem `NullOrdering` (padrão NULLS LAST).
- D8: `ToChannel` limitado (1024, `FullMode.Wait`); erro e cancelamento completam o leitor.
- D9: `ToAsyncEnumerable` mantém o nome mesmo com o homônimo do net10.
- D10: `GroupedQuery` ganha só mapas, `ToMultiMap` e `ToLookup`.
- D11: FQ0004 com severidade Info e CodeFix.
- D12: `ToOrderedMap` só no net9+ (`#if`), com `PublicAPI` por alvo.
- D13: `ToBitArray` só sobre `Query<bool>`.
- D14: `CopyTo(Span<T>)` lança `ArgumentException` ao passar do tamanho, depois de escrever o que coube.

## Implementação por fase

### Fase 2: listas, arrays e buffers

- `ToList` devolve `List<T>`, o que o CA1002 desaconselha numa API pública. A supressão é pontual, no método, com
  justificativa: é o contrato do `Enumerable.ToList` que o código existente já usa (D2).
- `ToArray` delega ao `Enumerable.ToArray`, que já usa a contagem conhecida. `ToImmutableArray` usa
  `MoveToImmutable` quando a contagem bate e evita a cópia final.
- `ToArraySegment` cresce dobrando um array e devolve o segmento ocupado: com contagem conhecida, o array tem o
  tamanho exato; sem ela, pode haver folga depois do segmento.
- `CopyTo(Span<T>)` não passa por `To()`, porque um `Span<T>` não pode ser capturado por um materializador; ainda
  assim enumera a consulta uma vez.
- A resolução de sobrecarga é testada com o Roslyn (`OverloadResolutionTests`): sobre `Query<T>` o compilador
  escolhe `ListMaterializationExtensions`; sobre outra sequência, e em `ToHashSet`/`ToDictionary`, o LINQ.

### Fase 3: conjuntos

- `ToSet`, `ToImmutableSet` e `ToFrozenSet` usam `EqualityFor`; `ToSortedSet` e `ToImmutableSortedSet`, `OrderFor`.
  Com o COLLATE `OrdinalIgnoreCase`, "TI" e "ti" contam uma vez.
- Conjuntos ordenados seguem o comparador: com os padrões, `NULL` vem primeiro (como `NullOrdering.SqlServer`). A
  regra NULLS LAST do D7 vale para a `PriorityQueue`, que tem um parâmetro de ordenação de nulos; um conjunto
  ordenado tem só o comparador, e mudar a posição do nulo exigiria embrulhar o comparador do usuário.
- `ToSet` guarda, entre valores equivalentes, o primeiro na ordem da consulta. Não pré-aloca pela contagem de
  linhas (revisto na Fase 8: o benchmark mostrou 56 vezes mais memória que o `ToHashSet` quando há poucos valores
  distintos).
- Propriedades (FsCheck): `ToSet` tem os mesmos valores que `Distinct`; os conjuntos ordenados são
  `Distinct().Order()`; congelado e imutável concordam com o `HashSet`.

### Fase 4: mapas e multimapas

- `KeyedMaterializer` concentra as regras de chave para todos os mapas. Cada mapa fornece um `IDictionary` de
  montagem (o próprio `Dictionary`, `SortedDictionary`, `SortedList`, `ConcurrentDictionary`, `OrderedDictionary` ou
  `ImmutableDictionary.Builder`) e o passo final (`ToImmutable`, `ToFrozenDictionary`, `ReadOnlyDictionary`). O
  `IKeyedCollectionBuilder` do desenho virou esse par de funções sobre `IDictionary`, que já tem `TryAdd` e
  indexador: uma interface a menos, e um mapa novo continua sendo só um par de funções.
- Sobrecargas sem parâmetros opcionais. O analisador de API pública (RS0026) proíbe mais de uma sobrecarga com
  opcionais, porque acrescentar um parâmetro depois quebra quem compilou contra a versão anterior. Cada mapa tem três
  formas por seletor: `(chave)`, `(chave, política)` e `(chave, comparador, política)`, com e sem `valueSelector`.
- `where TKey : notnull`, como no `ToDictionary` do LINQ: o compilador avisa quando a chave pode ser nula, e a
  execução lança `NullKeyException` com a linha.
- `ToOrderedMap` só existe no net9+ (D12). A API fica em `PublicAPI/net9.0/`, incluída apenas nesses alvos. Com
  `KeepLast`, a entrada fica na posição da primeira ocorrência, com o valor da última, como um `UPSERT`.
- Os doc-tests passam a definir `NET8_0_OR_GREATER`, `NET9_0_OR_GREATER`... conforme o runtime, para que exemplos com
  `#if` sejam compilados e executados no alvo certo.
- `ToLookup` delega ao LINQ, que já aceita a chave nula como grupo. `ToMultiMap` devolve listas somente leitura.
- `GroupedQuery`: `ToMap(valor do grupo)`, `ToMultiMap()` e `ToLookup()` (D10), com o comparador padrão da chave,
  que é o mesmo do `GROUP BY`.
- Paridade com o SQLite: `INSERT OR IGNORE` = `KeepFirst`, `INSERT OR REPLACE` = `KeepLast`, `INSERT` com
  `UNIQUE` = `Throw`, `NOT NULL` = `NullKeyException`, contagens do `GROUP BY` = `ToLookup` (com o grupo `NULL`) e
  `SELECT DISTINCT` = `ToSet`.

### Fase 5: filas, pilhas e coleções concorrentes

- `ToQueue`, `ToImmutableQueue` e `ToConcurrentQueue` mantêm a ordem da consulta na saída; `ToStack`,
  `ToImmutableStack` e `ToConcurrentStack` a invertem (o último lido sai primeiro), como qualquer pilha.
- `ToPriorityQueue` embrulha o comparador em `NullAwareComparer`: com `NullOrdering.Default`, prioridades `NULL` saem
  por último (D7); `NullOrdering.First` as põe na frente. A `PriorityQueue` do BCL não é estável: empates saem em
  ordem não especificada, e a documentação diz isso.
- Prioridade de texto sem comparador usa `FluentQueryOptions.Collation` (D5).
- `ToConcurrentBag` não tem ordem definida; os testes comparam como multiconjunto.
- Testes de concorrência: as coleções concorrentes aceitam escritas de várias threads depois de materializadas, e a
  mesma consulta materializada por 8 threads ao mesmo tempo dá o mesmo resultado em todas.

### Fase 6: assíncrono

- `ToAsyncEnumerable(CancellationToken)` não executa nada na chamada: cada `await foreach` executa a consulta uma vez,
  linha a linha. O enumerador devolve `ValueTask` já concluídos, sem máquina de estado assíncrona nem alocação por
  linha. Um token passado a `WithCancellation` tem precedência sobre o da chamada.
- D9 confirmado com o Roslyn: no net10, `System.Linq.AsyncEnumerable.ToAsyncEnumerable` existe sobre `IEnumerable<T>`,
  mas sobre `Query<T>` o compilador escolhe o nosso, que é mais específico; em outras sequências continua a BCL.
- `ToChannel(capacity = 1024, CancellationToken)` (D8) inicia o produtor numa tarefa de fundo já na chamada. O canal é
  limitado com `FullMode.Wait` e escritor único: a memória fica em `capacity` linhas, e o produtor espera o consumidor.
- Erros não se perdem: um erro da consulta completa o canal. `ReadAllAsync`, `WaitToReadAsync` e `Completion` o
  relançam como veio; `ReadAsync` lança `ChannelClosedException` com ele em `InnerException`, que é o comportamento
  da BCL. Cancelar o token completa o leitor com `OperationCanceledException`.
- Uma sobrecarga só para cada método, com parâmetros opcionais, o que o RS0026 permite.
- Testes: preguiça e uma execução por enumeração, cancelamento, contrapressão (com capacidade 2, no máximo 3 linhas
  produzidas antes da leitura), erro, cancelamento do produtor e 4 consumidores lendo cada linha uma vez.

### Fase 7: analisador FQ0004

- Padrões: `new HashSet<T>(q[, comparador])`, `q.ToHashSet([comparador])`, `q.ToDictionary(...)` e as mesmas chamadas
  depois de um `ToList()`/`ToArray()` sobre a consulta. Fora de `Query<T>` (uma `List<T>` comum, uma variável
  intermediária) nada é sinalizado: a sugestão só vale quando o FluentQuery tem o método direto.
- Severidade Info (D11): o código original está correto; a troca economiza a cópia intermediária, usa a contagem da
  consulta e o `FluentQueryOptions.Collation`. A mensagem e a descrição dizem que a chave duplicada passa a ser
  `DuplicateKeyException` e a nula, `NullKeyException`, em vez de `ArgumentException`.
- A correção reordena argumentos nomeados (`elementSelector:` antes de `keySelector:`) pela posição do parâmetro e
  acrescenta `DuplicateKeyPolicy.Throw` quando há comparador, porque o `ToMap` não tem a sobrecarga
  `(chave, comparador)` (RS0026) e `Throw` é o comportamento do `ToDictionary`. Acrescenta `using FluentQuery;`
  quando falta.
- Analisador e correção em classes novas (`MaterializationAnalyzer`, `MaterializationCodeFixProvider`): os
  analisadores FQ0001 a FQ0003 não mudam.
- `ToDictionary()` sobre pares chave/valor, sem seletor, não é sinalizado: o `ToMap` sempre pede o seletor.

## Consequências

- Os assemblies Immutable, Channels, Concurrent e ObjectModel passam a ser referenciados pelo núcleo; o tamanho do
  pacote não muda, porque eles já estão no runtime.
- `catch (FluentQueryException)` agora captura também os erros de chave das coleções.
