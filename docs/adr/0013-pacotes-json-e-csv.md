# ADR 0013: pacotes FluentQuery.Json e FluentQuery.Csv, e a base `FluentQueryException`

- Status: aceito (JSON/CSV, Fase 1). Revisa a seção 4 do ADR 0012.
- Data: 2026-11-29

## Contexto

O FluentQuery lê XML pelo pacote opcional `FluentQuery.Xml`. A nova missão pede entrada por JSON e CSV no mesmo
padrão, sem que o núcleo ganhe dependências ou passe a conhecer esses formatos. O plano aprovado
("FluentQuery: plano de entrada JSON e CSV") fixou oito decisões, D1 a D8, registradas aqui.

## Decisões

### D1. Base `FluentQueryException` no núcleo

- `FluentQuery.FluentQueryException` é abstrata, deriva de `System.Exception`, tem os três construtores padrão
  (protegidos) e `public virtual string? SqlState`, que devolve `null` por padrão. Cada exceção derivada sobrescreve
  com o seu código.
- `JsonDeserializationException` (SQLSTATE `22032`, *invalid JSON text*, SQL:2016) e `CsvFormatException`
  (SQLSTATE `22P04`, o código do PostgreSQL para `COPY` com arquivo mal formado) derivam dela. Um único
  `catch (FluentQueryException)` captura qualquer erro de dados dos pacotes de entrada.
- **As três exceções do ADR 0012 não mudam de base.** `CardinalityViolationException` e
  `RecursionLimitExceededException` continuam `InvalidOperationException`; `InvalidPatternException` continua
  `FormatException`. Trocar a base quebraria `catch` existentes; o C# não tem herança múltipla. Um teste
  (`CoreExceptions_AreNotFluentQueryExceptions_ToKeepTheirBclBaseTypes`) registra essa escolha.
- `SqlState` virou propriedade virtual, e não parâmetro de construtor, porque `base(message, sqlState)` e
  `base(message, innerException)` seriam ambíguos com `null` e porque o CA1032 exige os construtores padrão.
- As mensagens dizem onde e o que fazer, nunca o valor lido. O valor de um campo CSV só aparece em
  `CsvFormatException.Field` quando a leitura pede explicitamente (`IncludeFieldInErrors`).
- Os construtores com localização (caminho, linha, coluna) são `internal`: só os leitores dos pacotes os preenchem.
  Assim a API pública fica com os três construtores padrão e cresce sem quebra.

### D2. Testes de propriedade com FsCheck 3; CsvHelper só nos benchmarks

FsCheck entra apenas nos projetos de teste. CsvHelper aparece só em `benchmarks/` como referência de desempenho;
nenhum pacote publicado depende dele.

### D3. Delimitador `,` por padrão e predefinição `CsvOptions.PtBr`

O padrão segue a RFC 4180. `CsvOptions.PtBr` usa `;` e cultura pt-BR, o formato que o Excel brasileiro grava. Não há
detecção automática do delimitador: ela erra em arquivos pequenos e muda o resultado sem aviso.

### D4. Gerador de código adiado para a 1.1

O caminho compatível com AOT na 1.0 é explícito: `CsvMap.For<T>(...)`, delegate ou `ICsvRecord<T>` no CSV;
`JsonTypeInfo<T>`, delegate ou `IJsonDeserializable<T>` no JSON. A reflexão fica nos métodos marcados com
`[RequiresUnreferencedCode]` e `[RequiresDynamicCode]`.

### D5. Subconjunto de JSONPath

`FromArray(path)` aceita `$`, `.nome`, `['nome']` e `[n]`. Filtros, curingas e descida recursiva ficam de fora: são
o que a própria consulta do FluentQuery faz depois.

### D6. Fonte de `Stream` enumerada uma única vez

Um `Stream` não volta ao início com segurança. Enumerar duas vezes uma consulta sobre `Stream` lança
`InvalidOperationException` com a sugestão de materializar antes (`.ToList()`). Fontes `string` e `byte[]` podem ser
enumeradas várias vezes.

### D7. `ToCsv` na Fase 5

A escrita entra nesta versão, com proteção contra injeção de fórmulas: campos que começam com `=`, `+`, `-`, `@`,
tabulação ou CR recebem o prefixo `'`.

### D8. `docs/arquitetura.md`

Uma página-índice da arquitetura (núcleo, pacotes opcionais, regras de dependência e os ADRs) entra na Fase 6.

## Regras de arquitetura

- Os dois pacotes entram em `Assemblies.Optional`: dependem só do núcleo e não um do outro.
- `Core_DoesNotDependOnDataFormatsDiOrUseCases` proíbe no núcleo os namespaces `System.Xml*` e `System.Text.Json*` e
  os assemblies dos pacotes opcionais.
- `Core_DoesNotReferenceDataFormatAssemblies` proíbe a referência a `System.Text.Json` e aos assemblies de XML. A
  regra "só BCL" não bastava: `System.Text.Json` começa com `System`.
- `Core_DoesNotMentionCsvOrJsonInTypeNames` impede tipos do núcleo com JSON ou CSV no nome.
- `CsvPackage_ReferencesOnlyTheCoreAndTheBaseClassLibrary`: o pacote CSV não tem nenhuma dependência além do núcleo e
  da BCL (nem `System.Text.Json`).

## Pacotes

- Os ids `FluentQuery.Json` e `FluentQuery.Csv` estavam livres no nuget.org em 2026-11-29 (consulta à API
  `v3-flatcontainer`, resposta 404).
- Cada pacote tem `README.md` próprio, `PublicAPI.*.txt`, `InternalsVisibleTo` para o seu projeto de teste e entra em
  `check_packages.py`, no DocFX e na cobertura mínima do CI (95% de linhas e 90% de ramos, como o núcleo).

## Consequências

- `catch (FluentQueryException)` não captura as três exceções do núcleo. A documentação diz isso na própria classe.
- Os pacotes JSON e CSV são publicados com o mesmo número de versão do núcleo (MinVer, mesma tag).
