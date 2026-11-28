using System;
using System.Collections.Generic;
using System.Linq;

namespace FluentQuery;

/// <summary>Um critério de ORDER BY. A ordenação é estável (empates mantêm a ordem de entrada).</summary>
/// <typeparam name="T">Tipo das linhas.</typeparam>
internal interface IOrdering<T>
{
    IOrderedEnumerable<T> OrderFirst(IEnumerable<T> rows);

    IOrderedEnumerable<T> OrderNext(IOrderedEnumerable<T> rows);
}

internal sealed class Ordering<T, TKey>(
    Func<T, Maybe<TKey>> key,
    bool descending,
    NullOrdering nulls,
    IComparer<TKey>? comparer) : IOrdering<T>
{
    private readonly MaybeComparer<TKey> _comparer = new(descending, KeyComparer.NullsFirst(nulls, descending), comparer);

    // A direção fica no comparador (e não em OrderByDescending) para que NULLS FIRST/LAST
    // seja aplicado depois da inversão, como no SQL.
    public IOrderedEnumerable<T> OrderFirst(IEnumerable<T> rows) => rows.OrderBy(key, _comparer);

    public IOrderedEnumerable<T> OrderNext(IOrderedEnumerable<T> rows) => rows.ThenBy(key, _comparer);
}

internal sealed class MaybeComparer<TKey>(bool descending, bool nullsFirst, IComparer<TKey>? comparer) : IComparer<Maybe<TKey>>
{
    private readonly IComparer<TKey> _comparer = comparer ?? Comparers<TKey>.Default;

    public int Compare(Maybe<TKey> x, Maybe<TKey> y) => KeyComparer.Compare(x, y, descending, nullsFirst, _comparer);
}
