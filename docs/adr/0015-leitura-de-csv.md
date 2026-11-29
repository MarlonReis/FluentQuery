# ADR 0015: leitor de CSV próprio, em streaming

- Status: aceito (JSON/CSV, Fase 3)
- Data: 2026-11-29

## Contexto

O pacote `FluentQuery.Csv` não pode ter dependências (ADR 0013), precisa aceitar arquivos grandes e hostis, e tem que
ler os dois formatos que aparecem no Brasil: o da RFC 4180 (vírgula, cultura invariante) e o do Excel em pt-BR (ponto e
vírgula, `1.234,56`, `31/12/2025`).

## Decisões

### 1. Superfície pública desta fase

| Tipo | Papel |
|---|---|
| `CsvQuery` | `FromCsv(string \| TextReader \| Stream [, CsvOptions])` |
| `CsvSource` | `AsRows()`; os mapeamentos tipados entram na Fase 4 |
| `CsvRow` | `IReadOnlyDictionary<string, string?>`, com indexador por posição, `Get<T>`, `LineNumber` e `RecordNumber` |
| `CsvOptions` | formato, limites e modo de linhas inválidas; `Default`, `Rfc4180` e `PtBr` |
| `CsvInvalidRowHandling` | `Throw` (padrão) ou `Skip` |
| `CsvReport` | erros das linhas puladas, seguro para uso concorrente |

### 2. Leitor

- **Máquina de estados** por campo: sem aspas, com aspas, depois das aspas de fechamento. Cada estado é um método curto
  (regra de 30 linhas).
- **Busca vetorizada:** num campo sem aspas, `SearchValues<char>` procura delimitador, aspas, CR e LF de uma vez; num
  campo com aspas, `IndexOf` procura só as aspas. Os trechos entre esses caracteres são copiados em bloco para um
  buffer reaproveitado entre registros.
- **Quebras de linha:** CRLF, LF e CR sozinho; dentro de aspas, as quebras são preservadas e contadas, inclusive um
  CRLF dividido entre duas leituras do buffer.
- **O que é pulado:**
  - Linhas totalmente vazias, como fazem PostgreSQL e Excel. A RFC trataria essas linhas como um registro de um
    campo vazio.
  - O BOM, num texto, num `TextReader` ou num `Stream`. O `Stream` é lido como UTF-8 com detecção de BOM, o que
    reconhece também UTF-16.
- **Comentários** (`CommentPrefix`) só no começo de uma linha, inclusive antes do cabeçalho.
- **`Trim`** remove espaços e tabulações em volta do campo, fora das aspas. Sem `Trim`, um espaço antes das aspas faz
  delas aspas no meio do campo, e isso é erro: a RFC não permite.

### 3. Nulos (como `COPY ... CSV` do PostgreSQL)

Campo vazio sem aspas é `null` (`EmptyAsNull`, padrão); `""` com aspas é o texto vazio. Com `EmptyAsNull = false`,
os dois são texto vazio.

### 4. Cabeçalho e colunas

- A busca por nome não diferencia maiúsculas.
- Nome repetido no cabeçalho é erro fatal. Nomes vazios são aceitos e acessados por posição.
- Sem cabeçalho, as colunas se chamam `"0"`, `"1"`..., e o primeiro registro define a largura.
- Um registro com outra largura é erro de linha.

### 5. Erros

| Erro | Tipo | Com `Skip` |
|---|---|---|
| número de colunas diferente do cabeçalho | linha | pulado e registrado |
| aspas no meio de um campo sem aspas | linha | pulado (o resto da linha física é descartado) |
| caractere depois das aspas de fechamento | linha | pulado |
| aspas sem fechamento até o fim do arquivo | fatal | lança |
| coluna repetida no cabeçalho | fatal | lança |
| `MaxFieldLength`, `MaxRecordLength`, `MaxColumns`, `MaxRecords` | fatal | lança |

- A mensagem diz linha física, número do registro (sem o cabeçalho) e coluna: o nome, ou a posição contada a partir
  de 1 quando não há cabeçalho.
- O valor do campo só aparece, na mensagem e em `Field`, com `IncludeFieldInErrors`.
- `CsvRow.Get<T>` lança `CsvFormatException` com a mesma localização. Ela é lançada no código de quem chamou, e por
  isso não passa pelo `Skip`.

### 6. Conversão de valores

A conversão não usa reflexão: um `switch` por tipo, com `TryParse` e a cultura de `CsvOptions.Culture`.

- **Inteiros:** `NumberStyles.Integer`.
- **Reais e `decimal`:** `Float | AllowThousands`.
- **Datas e horas:** `AllowWhiteSpaces`.
- **Enums:** um nome (sem diferenciar maiúsculas) ou um número definido. Listas `A,B` e números fora do enum são
  rejeitados.
- **`char`:** exatamente um caractere.
- **Vazio** num tipo que não aceita nulo é erro, com a sugestão de usar o tipo anulável.

### 7. `CsvOptions.PtBr` criado no primeiro acesso

Com `InvariantGlobalization` (comum em contêineres e no Native AOT), `CultureInfo.GetCultureInfo("pt-BR")` lança.
Criar a predefinição num inicializador estático comum quebraria qualquer uso do tipo `CsvOptions`. Por isso ela fica
numa classe aninhada, que só é inicializada quando `PtBr` é lido.

### 8. Fontes de uma passada só (D6)

`TextReader` e `Stream` são lidos uma vez e não são fechados. O `StreamReader` criado sobre o `Stream` usa
`leaveOpen` e é descartado no fim da enumeração. Texto pode ser enumerado várias vezes e em paralelo.

## Consequências

- Um arquivo com aspas sem fechamento perto do começo só falha no fim, ou quando passa de `MaxFieldLength`. O limite
  padrão de 1 MB por campo impede que isso consuma memória sem fim.
- Os testes de propriedade gravam tabelas aleatórias pela RFC, com aspas em todos os campos ou só onde precisa, CRLF
  ou LF, e as leem de volta com pedaços de 1 a 40 caracteres. Também conferem a linha de cada registro.
