# ADR 0017: `ToCsv` com proteção contra injeção de fórmulas

- Status: aceito (JSON/CSV, Fase 5)
- Data: 2026-11-29

## Contexto

O CSV gravado pela biblioteca costuma ir para uma planilha. Um texto que começa com `=`, `+`, `-` ou `@` é executado
como fórmula pelo Excel e pelo LibreOffice: é a injeção de CSV (OWASP, *CSV Injection*). A gravação também precisa
voltar idêntica pela leitura da Fase 3, inclusive a diferença entre nulo e texto vazio.

## Decisões

### 1. API

`CsvWriting.ToCsv` são métodos de extensão sobre `IEnumerable<T>`, o que inclui uma `Query<T>`:

| Assinatura | Destino |
|---|---|
| `ToCsv(TextWriter, CsvMap<T>)` / `ToCsv(TextWriter, CsvMap<T>, CsvOptions)` | grava no `TextWriter`, sem fechá-lo |
| `ToCsv(CsvMap<T>)` / `ToCsv(CsvMap<T>, CsvOptions)` | devolve o texto |

O `CsvMap<T>` da Fase 4 define as colunas e os valores. O mesmo mapeamento lê e grava, sem reflexão. Os métodos não
são `[Pure]`: a sobrecarga com `TextWriter` tem efeito colateral.

### 2. Formato

- **Aspas:**
  - Só quando o texto tem delimitador, aspas, CR ou LF, quando começa ou termina com espaço ou tabulação (para
    sobreviver a `Trim`), ou quando começa com o prefixo de comentário.
  - O texto vazio é gravado como `""`, e `null` como campo vazio. Lido com `EmptyAsNull`, cada um volta como era.
- **Valores:**
  - Números na cultura de `CsvOptions.Culture`. Com `PtBr`, `1234,5` e delimitador `;`.
  - Datas e horas em ISO 8601 (`yyyy-MM-dd`, `HH:mm:ss.FFFFFFF`, `...K`, `...zzz`). São legíveis de volta em
    qualquer cultura e não têm a ambiguidade de `01/02`.
  - `bool` como `true`/`false`, enums pelo nome, e os demais tipos por `IFormattable` na cultura.
- **Quebra de linha:** `CsvOptions.NewLine`, com CRLF por padrão (RFC 4180). Aceita só `"\r\n"`, `"\n"` e `"\r"`:
  outro valor quebraria a leitura.
- **Cabeçalho:** os nomes do mapeamento, quando `HasHeader`.

### 3. Injeção de fórmulas (D7)

Com `CsvOptions.EscapeFormulas` (padrão `true`), um campo de **texto** (`string` ou `char`) que começa com `=`,
`+`, `-`, `@`, tabulação ou CR recebe o prefixo `'`, como recomenda a OWASP. Se o texto também precisar de aspas,
ele é gravado entre aspas.

- **Números, datas e outros tipos não são alterados.** `-5` num `int` continua `-5`: um número não executa nada, e
  prefixá-lo corromperia os dados. A decisão depende do tipo do valor, não do texto gravado.
- **Nomes de colunas** não recebem o prefixo: vêm do código, não do usuário.
- Com `EscapeFormulas = false`, a gravação é fiel ao texto. Serve para quando o destino não é uma planilha.

## Consequências

- Um texto do usuário que comece com `-` (como `-abc`) volta da leitura como `'-abc`. Quem precisa do valor exato e
  não vai abrir o arquivo numa planilha desliga a proteção.
- Os testes de propriedade conferem duas coisas:
  - Sem a proteção, gravar e ler com o mesmo `CsvMap<T>` devolve os mesmos registros.
  - Com a proteção, nenhum campo de texto lido de volta começa como fórmula.
