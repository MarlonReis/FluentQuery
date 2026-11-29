# ADR 0011: documentação verificada, `[Pure]`, analisadores no pacote e correção de `IS TRUE`

- Status: aceito (Fase 5)
- Data: 2026-11-29

## Contexto

A Fase 5 pedia XML docs em português em todo membro público, com `<example>` e SQL equivalente, exemplos que
compilam, atributos para ferramentas, analisadores FQ0001 a FQ0003 com CodeFix, guias e DocFX sem avisos.
Documentação que não é compilada envelhece em silêncio: um exemplo errado no IntelliSense ensina o uso errado.

## Decisões

### 1. Doc-tests compilam e executam todos os exemplos

O projeto `tests/FluentQuery.DocTests` extrai:

- cada `<example><code>` dos arquivos XML gerados pelo build dos quatro pacotes;
- cada bloco ` ```csharp ` do `README.md` e de `docs/**/*.md` (exceto `docs/adr/` e `docs/fase-*/`).

Cada exemplo vira o corpo de um método de uma classe que herda `Vocabulario`, um conjunto fixo de dados de
exemplo (`funcionarios`, `q`, `vendas`, `estoque`, `entrada`...). Linhas `using` no início sobem para o arquivo, e
declarações de tipo na coluna 0 saem do método. A compilação usa nulabilidade ativada; qualquer erro ou aviso falha
o teste, exceto CS0168, CS0219 e CS8321 (variável ou função local não usada, comuns em exemplos curtos). Depois de
compilar, cada exemplo é **executado** numa instância nova, então exceções também falham.

Blocos ` ```cs ` são trechos ilustrativos (código interno simplificado) e não são compilados. A convenção está no
README.

Um segundo teste usa os símbolos do Roslyn para exigir `<example><code>` em todo tipo e método público. Ficam de
fora overrides, `Equals`, `Deconstruct`, `GetEnumerator`, membros `[EditorBrowsable(Never)]`, construtores sem
parâmetros e construtores posicionais de `record`. Propriedades e membros de enum são cobertos pelo exemplo do tipo.

### 2. `[Pure]` com `CONTRACTS_FULL`

`System.Diagnostics.Contracts.PureAttribute` é `[Conditional("CONTRACTS_FULL")]`: sem o símbolo, o compilador não
emite o atributo e nenhuma ferramenta o vê. `src/Directory.Build.props` define `CONTRACTS_FULL` para as bibliotecas.
O símbolo não ativa nada além disso (o reescritor de Code Contracts não existe no .NET moderno). Com o atributo
emitido, o CA1806 do próprio SDK e o FQ0003 apontam resultados descartados de métodos puros, como
`q.Where(...).EqualTo(1);` sem atribuição. São 310 métodos marcados no núcleo e no `FluentQuery.Xml`; os pacotes
`InPlace` e `DI` têm efeito colateral por definição e não usam o atributo.

### 3. Analisadores dentro do pacote principal

`FluentQuery.Analyzers` (netstandard2.0) vai para `analyzers/dotnet/cs` do `.nupkg` do `FluentQuery`, por uma
`ProjectReference` com `ReferenceOutputAssembly=false`. Quem instala o núcleo recebe os avisos sem um pacote a
mais, e o assembly do núcleo continua referenciando só a BCL (os testes de arquitetura verificam).

| Id | Severidade | Aviso | CodeFix |
| --- | --- | --- | --- |
| FQ0001 | Warning | `Where`/`And`/`Or` com lambda booleana que não termina num operador: o predicado C# ignora `NULL` | trocar por `Filter` |
| FQ0002 | Warning | `EqualTo(null)`/`NotEqualTo(null)`: sempre `UNKNOWN` | `IsNull()`/`IsNotNull()` |
| FQ0003 | Warning | resultado de método `[Pure]` do FluentQuery descartado | nenhum |

### 4. Correção de comportamento: `IS TRUE`/`IS FALSE` sobre `bool?`

**Mudança de comportamento.** Antes, `IsTrue()`/`IsFalse()` existiam só para colunas `bool`, e `Not().IsTrue()`
sobre `NULL` devolvia `UNKNOWN` (a linha era descartada). No SQL, testes booleanos nunca devolvem `UNKNOWN`:
`NULL IS TRUE` é `FALSE`, logo `NULL IS NOT TRUE` é `TRUE`. Agora há sobrecargas para `ICondition<T, bool?>` e as
quatro usam `BooleanTestPredicate<T, TProp>`. Cinco casos de paridade com o SQLite cobrem `IS TRUE`,
`IS NOT TRUE`, `IS FALSE`, `IS NOT FALSE` e a combinação com `OR`. Implementações externas de `ICondition` caem em
`Satisfies`, como antes.

### 5. Sobrecargas de `Min`/`Max` para `struct?` descartadas

Ao escrever os exemplos, tentamos sobrecargas de `Min`/`Max` para colunas `TProp?` que devolveriam `Maybe<TProp>`.
Um teste de paridade mostrou que `Max(...).GetValueOrDefault()` passava a devolver `0` em vez de `null` quando todos
os valores eram nulos: uma mudança semântica silenciosa. A alteração foi revertida, e os exemplos usam a coluna
`int` `Idade`.

### 6. Regra de 30 linhas por método automatizada

`SourceRulesTests.NoMethodIsLongerThanTheLimit` conta, com Roslyn, as linhas do corpo de métodos, construtores,
acessores e funções locais em `src/`. O teste encontrou `MemberPath.VisitMethodCall` (33 linhas), que foi dividido.

### 7. DocFX

`docs/docfx.json` gera a referência dos quatro pacotes e publica guia, cookbook, notas de estudo, semântica de
NULL, cobertura SQL, SOLID e ADRs. O build roda com `--warningsAsErrors` e sai sem avisos. As saídas geradas
(`docs/_site`, `docs/api/*.yml`) ficam fora do Git.

## Consequências

- Mudar uma assinatura pública quebra os exemplos que a usam, e o build avisa. Manter a documentação custa uma
  edição a mais por mudança, mas ela não fica desatualizada.
- O `Vocabulario` é parte do contrato dos exemplos: renomear um dado de exemplo exige revisar os textos.
- Projetos consumidores que tratam avisos como erro podem ver FQ0001 a FQ0003 falhando o build após atualizar; a
  severidade pode ser ajustada no `.editorconfig`.
- `IS NOT TRUE` sobre `bool?` agora devolve as linhas `NULL`, o que pode mudar resultados de quem usava `Not().IsTrue()`
  esperando o comportamento anterior. Registrado no CHANGELOG.
