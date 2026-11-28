using System;
using System.Collections.Generic;
using System.Linq;
using FluentQuery.Internal;

namespace FluentQuery;

// Operações de conjunto. Aceitam qualquer IEnumerable<T>, inclusive outra Query<T>.
// Por padrão, textos são comparados de forma ordinal e os demais tipos por EqualityComparer<T>.Default
// (classes comuns comparam por referência; use records ou informe um comparador).
public sealed partial class Query<T>
{
    /// <summary>UNION (sem duplicados).</summary>
    /// <param name="other">Outra sequência.</param>
    /// <param name="comparer">Comparador de igualdade opcional.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> Union(IEnumerable<T> other, IEqualityComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Derive(AsEnumerable().Union(other, comparer ?? Comparers<T>.Equality), "UNION");
    }

    /// <summary>UNION ALL (mantém duplicados).</summary>
    /// <param name="other">Outra sequência.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> UnionAll(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Derive(AsEnumerable().Concat(other), "UNION ALL");
    }

    /// <summary>INTERSECT (sem duplicados).</summary>
    /// <param name="other">Outra sequência.</param>
    /// <param name="comparer">Comparador de igualdade opcional.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> Intersect(IEnumerable<T> other, IEqualityComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Derive(AsEnumerable().Intersect(other, comparer ?? Comparers<T>.Equality), "INTERSECT");
    }

    /// <summary>EXCEPT (sem duplicados).</summary>
    /// <param name="other">Outra sequência.</param>
    /// <param name="comparer">Comparador de igualdade opcional.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> Except(IEnumerable<T> other, IEqualityComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Derive(AsEnumerable().Except(other, comparer ?? Comparers<T>.Equality), "EXCEPT");
    }

    /// <summary>INSERT funcional: nova consulta com <paramref name="item"/> no fim (a fonte não muda).</summary>
    /// <param name="item">Linha acrescentada.</param>
    /// <returns>Nova consulta.</returns>
    public Query<T> Append(T item) => Derive(AsEnumerable().Append(item), "INSERT");

    /// <summary>INSERT funcional: nova consulta com <paramref name="item"/> no início (a fonte não muda).</summary>
    /// <param name="item">Linha acrescentada.</param>
    /// <returns>Nova consulta.</returns>
    public Query<T> Prepend(T item) => Derive(AsEnumerable().Prepend(item), "INSERT");
}
