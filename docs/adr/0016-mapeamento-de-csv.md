# ADR 0016: mapeamento de CSV para tipos

- Status: aceito (JSON/CSV, Fase 4)
- Data: 2026-11-29

## Contexto

`AsRows()` (ADR 0015) entrega texto. A missão pede mapeamento:
- por nome do cabeçalho, por `[CsvColumn]` ou por posição;
- com records e construtores imutáveis, anuláveis, enums, `DateOnly`, `TimeOnly` e `decimal`;
- com um caminho principal compatível com Native AOT.

O gerador de código ficou para a 1.1 (D4).

## Decisões

### 1. Quatro caminhos, todos compatíveis com trimming

| Método | Como lê | AOT |
|---|---|---|
| `As(Func<CsvRecord, T>)` | delegate sobre o registro atual | sim |
| `As(CsvMap<T>)` | mapeamento explícito: colunas declaradas + `Reads` | sim |
| `AsRecord<T>() where T : ICsvRecord<T>` | `static abstract T Read(CsvRecord)` | sim |
| `As<T>()` | reflexão sobre construtores e propriedades públicos | sim, com `[DynamicallyAccessedMembers]` |

`As<T>()` não leva `[RequiresUnreferencedCode]` nem `[RequiresDynamicCode]`.
- Só usa `GetConstructors`, `GetProperties`, `ConstructorInfo.Invoke` e `PropertyInfo.SetValue`.
- O tipo é preservado por `DynamicallyAccessedMembers(PublicConstructors | PublicProperties)`.
- Não usa `MakeGenericType` nem geração de código.
- O teste de Native AOT (`tests/FluentQuery.AotSmoke`) lê um record por esse caminho sem nenhum aviso IL.

Por isso `As<T>()` **não** detecta `ICsvRecord<T>`, ao contrário do JSON. Detectar exigiria instanciar um método
genérico em tempo de execução (`MakeGenericMethod`), que não é compatível com AOT. Quem implementa a interface usa
`AsRecord<T>()`.

### 2. `CsvRecord`

- É uma classe selada reaproveitada para todos os registros de uma enumeração, sem alocação por linha. Por isso só é
  válida durante a chamada.
- Membros: `Count`, `LineNumber`, `RecordNumber`, os indexadores por nome e por posição, `HasColumn`, `GetSpan` (os
  caracteres sem cópia) e `Get<T>`.
- Optamos por classe, e não `struct`: uma `struct` pública exigiria igualdade (CA1815) e daria a falsa impressão de
  ser um valor independente do leitor.

### 3. `CsvMap<T>`

- É imutável: `Column(nome, valor)` e `Reads(fábrica)` devolvem um novo mapeamento. `CsvMap.For<T>(m => ...)` monta
  a partir do vazio.
- As colunas declaradas servem a dois propósitos:
  - Na leitura, conferem o cabeçalho antes da primeira linha. Uma coluna ausente é erro fatal que lista as que faltam.
  - Na escrita (Fase 5), definem as colunas e os valores.
- Nomes repetidos (sem diferenciar maiúsculas) lançam `ArgumentException` ao montar.
- Ler com um mapeamento sem `Reads` lança `ArgumentException` na chamada de `As`.

### 4. Reflexão: escolha do construtor e das propriedades

1. **Construtores** públicos, do que tem mais parâmetros para o que tem menos. Vale o primeiro em que todo
   parâmetro tem coluna ou valor padrão. A coluna de um parâmetro é, em ordem:
   1. `[CsvColumn(Index = n)]`.
   2. `[CsvColumn("nome")]`, procurado no parâmetro e na propriedade de mesmo nome. Isso cobre
      `[property: CsvColumn]` em records posicionais.
   3. O nome do parâmetro, sem diferenciar maiúsculas.
   4. Sem cabeçalho, a posição do parâmetro.
2. **Depois do construtor**, as propriedades com `set` ou `init` públicos que não foram parâmetros e têm coluna.
   Setters privados e propriedades sem coluna ficam como estão.
3. **Struct sem construtor** que case parte de `default` e usa só as propriedades.
4. **Nenhum construtor serve:** erro fatal antes da primeira linha, com as colunas que o maior construtor exige.
5. **Tipo de membro não aceito** numa coluna (como `Uri`): `NotSupportedException`, que indica um mapeamento
   explícito.

### 5. Erros de linha no mapeamento

São erros de linha, sujeitos a `Skip` e ao `CsvReport`:
- conversão de um campo, com a coluna;
- exceção do construtor, com a causa em `InnerException`;
- `FormatException`, `OverflowException`, `InvalidCastException` e `ArgumentException` (só a própria) lançadas por
  um delegate ou mapa.

`ArgumentOutOfRangeException`, `ArgumentNullException` e as demais passam direto. Elas indicam erro de programação,
como uma posição errada, e com `Skip` fariam todas as linhas sumirem em silêncio.

Uma coluna inexistente pedida a `CsvRecord` por nome também é fatal, pelo mesmo motivo.

## Consequências

- O mesmo `CsvMap<T>` lê e grava, o que mantém leitura e escrita coerentes sem reflexão.
- Os testes de propriedade gravam registros tipados aleatórios e os leem de volta por reflexão.
