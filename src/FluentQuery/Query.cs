using System;
using System.Collections.Generic;

namespace FluentQuery;

/// <summary>Pontos de entrada do FluentQuery (cláusula <c>FROM</c>).</summary>
public static partial class Query
{
    /// <summary>FROM coleção: inicia uma consulta sobre <paramref name="source"/>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="source">Coleção de origem. Não é copiada: a consulta é adiada e lê a fonte a cada execução.</param>
    /// <returns>Uma nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="source"/> é nulo.</exception>
    public static Query<T> From<T>(IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new Query<T>(source);
    }

    /// <summary>FROM item: inicia uma consulta sobre um único item (uma linha).</summary>
    /// <typeparam name="T">Tipo do item.</typeparam>
    /// <param name="item">O item.</param>
    /// <returns>Uma consulta com uma única linha.</returns>
    public static Query<T> FromItem<T>(T item) => new([item]);
}

/// <summary>Extensões para iniciar consultas a partir de coleções.</summary>
public static class QueryExtensions
{
    /// <summary>Inicia uma consulta FluentQuery sobre a coleção (equivale a <see cref="Query.From{T}(IEnumerable{T})"/>).</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="source">Coleção de origem.</param>
    /// <returns>Uma nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="source"/> é nulo.</exception>
    public static Query<T> AsQuery<T>(this IEnumerable<T> source) => Query.From(source);
}

/// <summary>Extensões de achatamento (UNNEST).</summary>
public static class QueryFlattenExtensions
{
    /// <summary>UNNEST: achata uma consulta de coleções em uma consulta de itens. Coleções nulas são ignoradas.</summary>
    /// <typeparam name="T">Tipo dos itens.</typeparam>
    /// <param name="source">Consulta (ou sequência) de coleções.</param>
    /// <returns>Consulta com todos os itens, na ordem.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="source"/> é nulo.</exception>
    public static Query<T> Flatten<T>(this IEnumerable<IEnumerable<T>?> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new Query<T>(FlattenCore(source));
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
