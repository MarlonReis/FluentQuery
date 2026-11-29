# ADR 0012: empacotamento, AOT, exceções com SQLSTATE, benchmarks e CI

- Status: aceito (Fase 6)
- Data: 2026-11-29

## Contexto

A Fase 6 prepara a publicação no nuget.org. O plano pedia benchmarks contra LINQ com orçamento de regressão,
proteções de segurança, AOT e trimming, hierarquia de exceções, PublicApiAnalyzers e validação de pacote,
SourceLink e `.snupkg`, versão por MinVer (D11), CI em Windows, Linux e macOS e testes de mutação com Stryker.

## Decisões

### 1. Pacote

- `src/Directory.Build.props` concentra os metadados: licença `MIT` (D10) por expressão SPDX, `README.md` e
  `LICENSE` dentro do pacote, tags, `IncludeSymbols` com `.snupkg`, `EnablePackageValidation`.
- **Versão por MinVer** a partir de tags `vX.Y.Z`. Sem tag, a versão é `0.1.0-alpha.0.N` (N = commits desde o
  início), o que impede publicar sem querer uma versão estável.
- **SourceLink** vem do próprio SDK do .NET 8. No GitHub Actions, `ContinuousIntegrationBuild` normaliza os caminhos
  e as URLs do repositório entram no pacote. O nome do repositório não fica escrito no código: vem de
  `GITHUB_REPOSITORY`.
- **API pública congelada** com `Microsoft.CodeAnalysis.PublicApiAnalyzers`: cada pacote tem `PublicAPI.Shipped.txt` e
  `PublicAPI.Unshipped.txt`. Qualquer mudança na superfície pública falha o build até ser registrada no arquivo.
  Na primeira publicação, o conteúdo de `Unshipped` vai para `Shipped` e `PackageValidationBaselineVersion` passa a
  apontar para a versão publicada, para que a validação de pacote detecte quebras binárias.
- **Alvos**: `net8.0` sempre; `net9.0` e `net10.0` entram quando o SDK do build os conhece (MSBuild 17.12 e 18). O
  ambiente local tem só o SDK 8; o CI instala 8, 9 e 10 e gera o pacote com os três alvos (D3).

### 2. Ajustes de API exigidos pelos analisadores de API pública

- `AddFluentQuery(services, FluentQueryOptions? options = null)` virou duas sobrecargas, `AddFluentQuery(services)` e
  `AddFluentQuery(services, options)` (RS0027). Chamadas existentes continuam compilando; só `AddFluentQuery(null)`
  deixa de compilar.
- `XmlSource.As<T>(Func<string, T>? deserializer = null)` virou `As<T>()` e `As<T>(Func<string, T>)`. A primeira usa
  reflexão e é marcada para trimming (abaixo); a segunda é compatível com AOT e rejeita `null`.
- As duas sobrecargas de `WithAggregate` e de `WindowFunctions.Aggregate` (valor `TValue` ou `TValue?` de struct)
  mantêm parâmetros opcionais. A regra RS0026 foi suprimida nesses quatro métodos com justificativa no código: as
  sobrecargas nascem juntas na 1.0 e o compilador escolhe pelo tipo do seletor, sem ambiguidade.

### 3. Trimming e Native AOT

`IsAotCompatible` e `IsTrimmable` estão ligados nos quatro pacotes, e os avisos `IL2xxx`/`IL3xxx` viram erro.
O que precisou mudar:

- `MemberPath` usava `MakeGenericMethod`; agora obtém o método genérico já fechado por um delegate.
- **Bug real encontrado pelo binário nativo**: o cache de expressões (`ExpressionKey`) usava `MemberInfo.MetadataToken`,
  que não existe em Native AOT e lançava `InvalidOperationException` na primeira consulta. A chave passou a usar os
  tipos dos parâmetros para distinguir sobrecargas; um teste novo cobre isso.
- Junções com chave anônima leem as propriedades da chave para aplicar a regra de `NULL` composto. O parâmetro
  `TKey` de `InnerJoin`/`LeftJoin`/`RightJoin`/`FullJoin` ganhou `[DynamicallyAccessedMembers(PublicProperties)]`.
  Quando a chave é declarada como `object`, o caminho por reflexão sobre o tipo em tempo de execução continua, com
  a limitação documentada em `docs/aot.md`.
- `InnerJoinUsing`, `LeftJoinUsing`, `NaturalJoin` e `XmlSource.As<T>()` são marcados com
  `[RequiresUnreferencedCode]`: dependem de reflexão por natureza, e o aviso vai para o código de quem os usa.

`tests/FluentQuery.AotSmoke` é publicado com `PublishAot` e executado no CI nos três sistemas.

### 4. Exceções com SQLSTATE

Três exceções públicas, todas `sealed` e derivadas da exceção da BCL que já era lançada, para que nenhum `catch`
existente deixe de funcionar:

| Exceção | Base | SQLSTATE | Quando |
| --- | --- | --- | --- |
| `CardinalityViolationException` | `InvalidOperationException` | `21000` | `AsScalar` com mais de uma linha; `Upsert` com chave repetida na entrada; `MERGE` que afetaria a mesma linha duas vezes |
| `RecursionLimitExceededException` | `InvalidOperationException` | `54001` | `WITH RECURSIVE` acima de `maxRecursion` |
| `InvalidPatternException` | `FormatException` | `22025` ou `2201B` | padrão `LIKE`/`ILIKE`/`SIMILAR TO` com escape no fim ou mal formado |

Não há uma base comum `FluentQueryException`: uma única base não poderia derivar ao mesmo tempo de
`InvalidOperationException` e de `FormatException`, e trocar a base quebraria quem já captura essas exceções.
O código SQLSTATE (`SqlState`) permite tratar os erros como num banco de dados. Erros de uso da API
(`ArgumentException` e derivadas, `WITH TIES` sem `ORDER BY`, `Maybe.Value` sem valor) continuam com as exceções da BCL.

O teste de arquitetura `PublicTypes_AreImmutable` passou a olhar só campos e propriedades declarados nos assemblies
da biblioteca: as exceções herdam de `System.Exception` estado mutável que não é nosso (`_message`, `Source`,
`HelpLink`). A regra continua valendo para tudo o que a biblioteca declara.

### 5. Benchmarks com orçamento de regressão

`benchmarks/FluentQuery.Benchmarks` (BenchmarkDotNet) compara seis consultas com o equivalente em LINQ: `WHERE`,
`AND`/`OR`, `ORDER BY` + `FETCH`, `JOIN`, `GROUP BY` + `SUM` e `ROW_NUMBER`. Antes de medir, o programa confere que
cada par devolve o mesmo resultado. Com `--budget`, compara a razão FluentQuery/LINQ de cada par com
`budget.json` e sai com código 1 se algum passar do limite. Razões são mais estáveis entre máquinas que tempos
absolutos. Os limites iniciais são cerca de 1,5 vez a razão medida na Fase 6 (`docs/fase-6/benchmarks.md`).

### 6. Segurança

`SECURITY.md` descreve como relatar vulnerabilidades e as proteções existentes (timeout de regex, `SIMILAR TO` em
tempo linear, XML sem DTD e sem resolução externa, limite de recursão). O CI roda
`dotnet list package --vulnerable --include-transitive` e falha se houver dependência vulnerável. A primeira
execução encontrou o SQLite nativo dos testes de paridade (`SQLitePCLRaw.lib.e_sqlite3` 2.1.6, GHSA-2m69-gcr7-jv3q),
fixado em 2.1.14. Dependabot atualiza NuGet e Actions semanalmente.

### 7. CI

- `ci.yml`: build com `-warnaserror` e testes em Linux, Windows e macOS com os SDKs 8, 9 e 10; cobertura mínima de
  95% das linhas e 90% dos ramos no núcleo; Native AOT nos três sistemas; DocFX com `--warningsAsErrors`;
  `dotnet pack` com conferência do conteúdo (README, licença, XML docs, analisador, `.snupkg`); benchmarks com
  orçamento em `main` e em PRs com o rótulo `perf`.
- `release.yml`: em tags `v*`, testa, empacota e publica no nuget.org com o secret `NUGET_API_KEY`, no ambiente
  `nuget` (que pode exigir aprovação manual), e cria o GitHub Release.
- `mutation.yml`: Stryker.NET semanal e sob demanda, com meta de 80% (`stryker-config.json`).

## Consequências

- Mudanças na API pública passam a exigir uma linha em `PublicAPI.Unshipped.txt`, o que torna cada mudança
  visível na revisão.
- Os workflows só foram verificados localmente com o SDK 8 em Linux. A matriz Windows/macOS e os alvos `net9.0` e
  `net10.0` só ficam comprovados na primeira execução no GitHub; ajustes, se necessários, vão para o CHANGELOG.
- Publicar exige um repositório no GitHub e o secret `NUGET_API_KEY`, ainda não criados.
