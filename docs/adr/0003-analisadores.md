# ADR 0003: analisadores como erro e supressões justificadas

- Status: aceito (Fase 0)
- Data: 2026-11-28

## Decisão

`AnalysisLevel=latest-all`, `TreatWarningsAsErrors=true` e `EnforceCodeStyleInBuild=true` em todos os projetos.
Somente estas regras são desligadas, sempre no `.editorconfig` e com justificativa (decisão D4):

| Regra | Escopo | Motivo |
| --- | --- | --- |
| CA1710 | tudo | `Query<T>` é uma consulta adiada, não uma coleção; o sufixo `Collection` distorceria a API |
| CA1716 | tudo | `And`, `Or`, `Not`, `Case` são o vocabulário SQL da biblioteca (palavras reservadas só no VB.NET) |
| CA1303 | tudo | mensagens escritas direto em pt-BR; `.resx` só quando houver outro idioma |
| CA1000 | tudo | `Maybe<T>.None`/`Some` seguem o idioma de `Nullable<T>`/`ImmutableArray<T>.Empty` |
| CA1707, CA1515, CA1861 | `tests/` | convenções do xUnit (nomes com `_`, classes públicas, arrays em asserções) |

Nenhuma outra supressão é permitida sem novo ADR.
