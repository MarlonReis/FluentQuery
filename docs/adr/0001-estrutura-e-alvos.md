# ADR 0001: estrutura da solução e frameworks-alvo

- Status: aceito (Fase 0)
- Data: 2026-11-28

## Contexto

O código original não tinha solução estruturada, nunca tinha sido compilado e o núcleo
(`Query<T>`, `Maybe<T>`, `MemberPath`, `Condition`) não estava na pasta do projeto.

## Decisão

1. Solução com `src/FluentQuery` (núcleo, só BCL), `src/FluentQuery.Xml` e `tests/FluentQuery.Tests`.
   Os demais projetos do plano (arquitetura, paridade, benchmarks, analisadores, DI, amostra eSocial)
   entram nas fases em que passam a ter conteúdo.
2. Alvo `net8.0`. `INumber<T>` exige .NET 7+, então **não** haverá `netstandard2.1`: `#if` nas agregações
   duplicaria código e testes sem ganho real (decisão D3).
3. `net9.0`/`net10.0` entram no CI (Fase 6), onde os SDKs estão disponíveis. O `global.json` usa
   `rollForward: latestMajor` para aceitar SDKs mais novos.
4. O núcleo ausente foi **reconstruído** a partir da API usada pelo código existente e descrita no brief
   (decisão D1, aprovada com o plano).

## Consequências

- Se os arquivos originais do núcleo aparecerem, a diferença de API deve ser comparada e registrada.
- `EventoS300.cs` e o PDF também não estavam na pasta; a amostra `samples/ESocial.S3000` fica pendente.
