using System;
using System.Collections.Generic;

namespace FluentQuery;

/// <summary>Extensões de achatamento (UNNEST).</summary>
public static class QueryFlattenExtensions
{
    /// <summary>UNNEST: achata uma consulta (ou sequência) de coleções em uma consulta de itens. Coleções nulas são ignoradas.</summary>
    /// <typeparam name="T">Tipo dos itens.</typeparam>
    /// <param name="source">Consulta ou sequência de coleções.</param>
    /// <returns>Consulta com todos os itens, na ordem; herda as opções quando <paramref name="source"/> é uma <see cref="Query{T}"/>.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="source"/> é nulo.</exception>
    public static Query<T> Flatten<T>(this IEnumerable<IEnumerable<T>?> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return Query.From(FlattenCore(source), (source as Internal.IHasOptions)?.Options);
    }

    private static IEnumerable<T> FlattenCore<T>(IEnumerable<IEnumerable<T>?> source)
    {
        foreach (var inner in source)
        {
            if (inner is null)
            {
                continue;
            }

            foreach (var item in inner)
            {
                yield return item;
            }
        }
    }
}
