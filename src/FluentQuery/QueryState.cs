using System;
using System.Collections.Generic;
using System.Linq;

namespace FluentQuery;

/// <summary>
/// Estado imutável de uma <see cref="Query{T}"/>: fonte, predicado (WHERE), ordenação e paginação.
/// </summary>
/// <remarks>
/// A execução segue a ordem lógica do SQL: <c>FROM → WHERE → ORDER BY → OFFSET → FETCH</c>.
/// Uma operação que viria antes no SQL, aplicada depois de outra posterior (por exemplo, um
/// <c>Where</c> depois de <c>Take</c>), transforma a consulta atual em subconsulta (tabela derivada),
/// como faria o LINQ.
/// </remarks>
/// <typeparam name="T">Tipo das linhas.</typeparam>
internal sealed record QueryState<T>(
    IEnumerable<T> Source,
    Func<T, bool>? Predicate,
    IReadOnlyList<IOrdering<T>> Orderings,
    int Skip,
    int? Take)
{
    public static QueryState<T> From(IEnumerable<T> source) => new(source, null, [], 0, null);

    public bool HasPaging => Skip > 0 || Take is not null;

    public IEnumerable<T> Execute()
    {
        var rows = Source;

        if (Predicate is { } predicate)
        {
            rows = rows.Where(predicate);
        }

        if (Orderings.Count > 0)
        {
            var ordered = Orderings[0].OrderFirst(rows);
            for (var i = 1; i < Orderings.Count; i++)
            {
                ordered = Orderings[i].OrderNext(ordered);
            }

            rows = ordered;
        }

        if (Skip > 0)
        {
            rows = rows.Skip(Skip);
        }

        if (Take is { } take)
        {
            rows = rows.Take(take);
        }

        return rows;
    }
}
