using System;
using System.Collections.Generic;

namespace FluentQuery;

/// <summary>Pontos de entrada do FluentQuery (cláusula <c>FROM</c>) e funções escalares estáticas.</summary>
public static partial class Query
{
    /// <summary>FROM coleção: inicia uma consulta sobre <paramref name="source"/>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="source">Coleção de origem. Não é copiada: a consulta é adiada e lê a fonte a cada execução.</param>
    /// <param name="options">Opções; padrão: <see cref="FluentQueryOptions.Default"/>.</param>
    /// <returns>Uma nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="source"/> é nulo.</exception>
    public static Query<T> From<T>(IEnumerable<T> source, FluentQueryOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new Query<T>(source, options ?? FluentQueryOptions.Default);
    }

    /// <summary>FROM item: inicia uma consulta sobre um único item (uma linha).</summary>
    /// <typeparam name="T">Tipo do item.</typeparam>
    /// <param name="item">O item.</param>
    /// <param name="options">Opções; padrão: <see cref="FluentQueryOptions.Default"/>.</param>
    /// <returns>Uma consulta com uma única linha.</returns>
    public static Query<T> FromItem<T>(T item, FluentQueryOptions? options = null)
        => new([item], options ?? FluentQueryOptions.Default);
}
