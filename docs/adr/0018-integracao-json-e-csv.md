# ADR 0018: integração de JSON e CSV (paridade, benchmarks e mutação)

- Status: aceito (JSON/CSV, Fase 6)
- Data: 2026-11-29

## Contexto

As Fases 1 a 5 entregaram os pacotes `FluentQuery.Json` e `FluentQuery.Csv` com testes próprios. Faltava ligá-los
às mesmas garantias do núcleo: paridade com o SQLite, orçamento de desempenho, testes de mutação e documentação
compilada.

## Decisões

### 1. Paridade: a mesma bateria de `WHERE`, sobre os dois formatos

`DataFormatParityTests` reaproveita todos os casos de `WhereParityTests` (agora `internal`) e roda cada um três vezes
contra o SQLite:

- **CSV.** A tabela de paridade é gravada com `ToCsv` e lida de volta com `CsvQuery.FromCsv(...).As<Row>()`. Do lado
  do SQLite, o mesmo texto é carregado linha a linha numa tabela `c` com afinidade `INTEGER`, como faz o `.import`.
  O campo vazio sem aspas é `NULL` e `""` é o texto vazio, nos dois lados.
- **JSON.** A tabela vira `{"dados":{"itens":[...]}}`. O SQLite consulta
  `json_each($json, '$.dados.itens')` com `json_extract`; o FluentQuery consulta
  `JsonQuery.FromJson(...).As(ctx.Row).FromArray("$.dados.itens")`.
- Um teste de ida e volta confere que as duas leituras reproduzem a tabela original, e um `GROUP BY` com `SUM`
  sobre o JSON fecha o conjunto.

Assim, um erro de conversão (nulo virando zero, texto vazio virando nulo) aparece como divergência de `NULL` nos
mesmos casos que já protegem o núcleo. O projeto de paridade passa a referenciar os dois pacotes; o núcleo continua
sem saber deles (as regras de arquitetura olham os assemblies de `src/`, não os de teste).

### 2. Benchmarks contra System.Text.Json e CsvHelper, com orçamento

A classe `Formatos` mede quatro pares com 10 000 linhas. O orçamento em `budget.json` limita a razão
FluentQuery/linha de base:

| Par | Linha de base | FluentQuery | Medido (ShortRun, net8) | Orçamento |
| --- | --- | --- | --- | --- |
| `JsonArray` | `JsonSerializer.Deserialize<List<T>>` + LINQ | `FromArray()` + `WHERE` | 1,21 | 2,0 |
| `JsonLines` | `JsonSerializer.Deserialize` por linha | `FromJsonLines` + `WHERE` | 1,78 | 3,0 |
| `CsvTyped` | `CsvHelper.GetRecords<T>()` | `As<T>()` + `WHERE` | 0,98 | 2,0 |
| `CsvFields` | `CsvHelper.GetField<double>` | `As(r => r.Get<double>(...))` + `WHERE` | 0,57 | 1,5 |

- A folga segue a dos pares do núcleo: o `ShortRun` do CI oscila, e o orçamento existe para pegar regressões de
  ordem de grandeza, não variações de 10%.
- Antes de medir, o runner confere que cada par devolve o mesmo número; um par divergente encerra com código 2.
- `CsvHelper` entra só em `Directory.Packages.props` e no projeto de benchmarks (ADR 0013, D2). Nenhum pacote
  publicado o referencia.

### 3. Mutação: uma configuração por pacote, mesma meta

`stryker-config.json.json` e `stryker-config.csv.json` mutam cada pacote com os seus testes e os de paridade, com a
meta de 80% do núcleo (`break: 80`). `mutation.yml` roda as três configurações em matriz, sem `fail-fast`.

A primeira execução do JSON deu 80,44%, no limite. Os mutantes sobreviventes estavam quase todos no que o
usuário lê quando algo dá errado: posição absoluta do erro, fronteira de `MaxBytes` e `MaxItems`, texto das
mensagens de caminho inválido e do token encontrado, lixo depois do array. `JsonDiagnosticsTests` (25 casos) cobre
esses pontos com valores exatos; a pontuação subiu para 90,85%. Os sobreviventes restantes são equivalentes
(tamanho inicial do buffer, `checked` numa multiplicação que não estoura, reconferência do BOM) ou só de desempenho
(`Commit` da janela em documentos pequenos).

### 4. Documentação compilada

- Guia, seção 14 (fontes de dados), três receitas no cookbook, seção "Fontes de dados" em `cobertura-sql.md`,
  atualizações em `aot.md` e no README. Todos os blocos `csharp` são compilados e executados pelos doc-tests.
- `docs/arquitetura.md` (D8): página-índice com os pacotes, o fluxo das fontes de dados, as regras de dependência
  e a lista de verificações do CI.

### 5. Compatibilidade com o SDK 8

O Stryker roda o build pelo Buildalyzer, que não lê o log binário do SDK 10. Localmente ele foi executado com o
SDK 8 fixado temporariamente. Isso expôs uma diferença real: no C# 12, `Assert.Equal([...], consulta)` escolhe a
sobrecarga errada e tenta construir uma `Query<string>` pela expressão de coleção. O teste foi reescrito com
`new[] { ... }`, e a solução inteira volta a compilar com o SDK 8.

## Resultados

| Pacote | Mutantes testados | Pontuação | Meta |
| --- | --- | --- | --- |
| `FluentQuery.Csv` | 566 | 95,27% | 80% |
| `FluentQuery.Json` | 315 | 90,85% | 80% |

Stryker 4.4.1, net8.0, `coverage-analysis: perTest`, execução local de 2026-11-29.

## Consequências

- Uma mudança no núcleo que altere a semântica de `NULL` quebra agora 3 vezes mais casos de paridade, inclusive os
  que dependem de como cada formato representa a ausência de valor.
- O job de benchmarks do CI fica mais longo (8 casos a mais no `ShortRun`).
- O CI de mutação passa a ter três jobs semanais.
