# ADR 0010: DML funcional no núcleo e DML no lugar em pacote opcional

- Status: aceito (Fase 4, decisão D9 do plano)
- Data: 2026-11-28

## Contexto

O FluentQuery consulta coleções em memória com semântica SQL. Faltavam os comandos que alteram dados:
`INSERT`, `UPDATE`, `DELETE`, `TRUNCATE`, `UPSERT` (`ON CONFLICT`) e `MERGE`, com `RETURNING`.

Duas formas são possíveis em memória: devolver uma tabela nova (funcional) ou alterar a lista do chamador (no lugar).
A primeira combina com a `Query<T>` imutável e é segura entre threads; a segunda evita cópias quando a lista é a
fonte de verdade, mas tem efeito colateral e não é thread-safe.

## Decisão

1. **Núcleo, funcional.** `Query<T>` ganha `Insert`, `Update`, `Delete`, `Truncate`, `Upsert`, `InsertOrIgnore` e
   `Merge(...).When...().Execute()`. A "tabela" é o resultado da própria consulta, lido no momento do comando.
   A origem nunca é alterada. Cada comando devolve um `DmlResult<T>` já materializado com:
   `Rows` (nova tabela), `Inserted`, `Updated` (`RowChange<T>` com `Old`/`New`), `Deleted`, `AffectedCount` e
   `AsQuery()` para continuar consultando com as mesmas opções.
2. **Ordem estável.** As linhas que ficam mantêm a posição; atualizadas ficam no lugar; inseridas vão para o fim.
3. **`WHERE` do DML = linguagem do `WHERE`.** `Update(set, where)` e `Delete(where)` recebem o mesmo construtor
   usado em `AndGroup`, avaliado com lógica de três valores: só `TRUE` afeta a linha (`UNKNOWN` não atualiza nem
   exclui). O construtor é validado: `ORDER BY`, paginação ou projeção lançam `ArgumentException` (vale também para
   o `FILTER` das agregações). `Query.Condition<T>` e `Query.Predicate<T>` expõem esse compilador para extensões.
4. **`UPSERT` como no PostgreSQL.** `ON CONFLICT DO UPDATE` com chave explícita; chaves nulas nunca conflitam
   (`NULL`s são distintos numa restrição `UNIQUE`); duas linhas de entrada com a mesma chave são erro
   (`InvalidOperationException`), pois o comando não pode afetar a mesma linha duas vezes. `InsertOrIgnore` é o
   `ON CONFLICT DO NOTHING`. Divergência conhecida: o SQLite aceita chaves repetidas na entrada do `DO UPDATE`
   (aplica em sequência); seguimos o PostgreSQL por ser o comportamento do padrão `MERGE`.
5. **`MERGE` do padrão SQL.** Cláusulas `WHEN MATCHED [AND c] THEN UPDATE|DELETE`, `WHEN NOT MATCHED [AND c] THEN
   INSERT` e `WHEN NOT MATCHED BY SOURCE [AND c] THEN UPDATE|DELETE`; em cada grupo vence a primeira aplicável;
   chaves nulas nunca casam; afetar a mesma linha de destino duas vezes é erro; linhas inseridas não participam do
   casamento. O construtor é imutável e lê destino e origem só no `Execute()`.
6. **`TRUNCATE` sem `RETURNING`.** Como no SQL, não informa linhas nem contagem (`AffectedCount = 0`).
7. **Pacote opcional `FluentQuery.InPlace`.** Extensões de `IList<T>` com sufixo `InPlace` (`InsertInPlace`,
   `UpdateInPlace`, `DeleteInPlace`, `TruncateInPlace`, `UpsertInPlace`, `MergeInPlace`) que devolvem contagens.
   Dependem só do núcleo e reaproveitam a mesma semântica (`Query.Predicate`, `Upsert` e `Merge` funcionais).
   Ficam fora do núcleo para que o efeito colateral seja uma escolha explícita (outro pacote, outro `using`).

## Consequências

- Nenhuma quebra de API: só acréscimos. A validação do construtor do `FILTER` passa a rejeitar usos que antes eram
  ignorados em silêncio (por exemplo, `Take` dentro do filtro); isso não tinha efeito útil.
- Custo: cada comando funcional copia a tabela (O(n)). Para listas grandes atualizadas com frequência, o pacote
  `InPlace` evita a cópia em `Update`/`Delete`.
- `MERGE` e `InPlace` não têm paridade com o SQLite (sem `MERGE`); são cobertos por testes unitários calculados à mão.
  `UPDATE`, `DELETE` e `ON CONFLICT` têm 18 casos de paridade que comparam a tabela resultante e a contagem.
- Os testes de arquitetura passam a incluir o novo assembly: tipos públicos imutáveis, um tipo por arquivo, e a
  regra de que cada pacote opcional referencia só o núcleo.
