# Benchmarks da Fase 6

Medição local (VM Linux, SDK 8.0.134), `--budget --short` (ShortRun: 3 iterações). Use os números como ordem de grandeza;
o CI roda o mesmo comando e compara as razões com `benchmarks/FluentQuery.Benchmarks/budget.json`.

```text
BenchmarkDotNet v0.14.0, Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Xeon Processor 2.10GHz, 1 CPU, 4 logical and 4 physical cores
.NET SDK 8.0.134
  [Host]   : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX-512F+CD+BW+DQ+VL+VBMI
```

| Method                 | Categories  | N     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|----------------------- |------------ |------ |----------:|-----------:|----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| AndOrLinq              | AndOr       | 10000 |  62.51 us |  30.256 us |  1.658 us |  1.00 |    0.03 |       - |       - |       - |      40 B |        1.00 |
| AndOrFluentQuery       | AndOr       | 10000 | 285.73 us | 206.098 us | 11.297 us |  4.57 |    0.19 |       - |       - |       - |   24633 B |      615.83 |
| GroupByLinq            | GroupBy     | 10000 | 235.31 us | 307.599 us | 16.861 us |  1.00 |    0.09 |  1.4648 |  0.2441 |       - |  221272 B |        1.00 |
| GroupByFluentQuery     | GroupBy     | 10000 | 211.98 us |  18.743 us |  1.027 us |  0.90 |    0.06 |  1.4648 |  0.2441 |       - |  221569 B |        1.00 |
| JoinLinq               | Join        | 10000 | 118.73 us |   4.323 us |  0.237 us |  1.00 |    0.00 |       - |       - |       - |    5720 B |        1.00 |
| JoinFluentQuery        | Join        | 10000 | 327.79 us | 236.340 us | 12.955 us |  2.76 |    0.09 |  3.4180 |       - |       - |  488113 B |       85.33 |
| OrderByTakeLinq        | OrderByTake | 10000 | 404.30 us | 642.625 us | 35.224 us |  1.01 |    0.11 | 71.2891 | 71.2891 | 71.2891 |  360336 B |        1.00 |
| OrderByTakeFluentQuery | OrderByTake | 10000 | 611.68 us | 545.378 us | 29.894 us |  1.52 |    0.13 | 99.6094 | 99.6094 | 99.6094 |  457269 B |        1.27 |
| RowNumberLinq          | RowNumber   | 10000 | 353.98 us | 124.379 us |  6.818 us |  1.00 |    0.02 |  2.9297 |  0.4883 |       - |  398592 B |        1.00 |
| RowNumberFluentQuery   | RowNumber   | 10000 | 700.54 us | 132.347 us |  7.254 us |  1.98 |    0.04 |  5.8594 |  2.9297 |       - |  895146 B |        2.25 |
| WhereLinq              | Where       | 10000 |  83.18 us |  23.437 us |  1.285 us |  1.00 |    0.02 |       - |       - |       - |      40 B |        1.00 |
| WhereFluentQuery       | Where       | 10000 | 251.89 us | 211.070 us | 11.569 us |  3.03 |    0.13 |       - |       - |       - |    9593 B |      239.82 |

| Par | Razão medida | Orçamento |
| --- | --- | --- |
| Where | 3.03 | 4.5 |
| AndOr | 4.57 | 7.0 |
| OrderByTake | 1.51 | 2.5 |
| Join | 2.76 | 4.0 |
| GroupBy | 0.90 | 1.5 |
| RowNumber | 1.98 | 3.0 |

## Leitura

- **WHERE e AND/OR (3 a 4,6 vezes o LINQ).** Cada linha passa pela árvore de predicados com `SqlBool` (lógica de três
  valores) e pela coluna compilada que devolve `Maybe<T>`. É o custo da semântica de `NULL`; a alocação por consulta
  é fixa (cerca de 10 a 25 KB), não cresce com o número de linhas.
- **JOIN (2,8 vezes).** O índice de junção materializa o lado direito e guarda a posição de cada linha (necessária
  para `RIGHT`/`FULL JOIN`), o que aloca cerca de 490 KB para 10 mil linhas contra 6 KB do LINQ. É o principal
  candidato a otimização depois da 1.0 (um índice sem posições para `INNER`/`LEFT`).
- **ORDER BY + FETCH (1,5 vez) e ROW_NUMBER (2 vezes).** Ordenação com `NULLS LAST` explícito e partições materializadas.
- **GROUP BY (0,9 vez).** Equivalente ao LINQ.

Os orçamentos ficam cerca de 50% acima da razão medida, para absorver o ruído das máquinas do CI sem deixar passar
uma regressão grande. Ajuste os limites com uma nova medição quando uma mudança intencional alterar o custo.
