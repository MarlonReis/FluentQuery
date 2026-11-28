using System;
using System.Collections.Generic;
using System.Linq;

namespace FluentQuery.Internal.Ordering;

internal sealed class ColumnOrdering<T, TKey>(
    IColumnAccessor<T, TKey> column,
    bool descending,
    NullOrdering nulls,
    IComparer<TKey>? comparer) : IOrderingSpecification<T>
{
    private readonly MaybeComparer<TKey> _comparer = new(descending, KeyComparer.NullsFirst(nulls, descending), comparer);

    // A direção fica no comparador (e não em OrderByDescending) para que NULLS FIRST/LAST
    // seja aplicado depois da inversão, como no SQL.
    public IOrderedEnumerable<T> OrderFirst(IEnumerable<T> rows) => rows.OrderBy(column.Get, _comparer);

    public IOrderedEnumerable<T> OrderNext(IOrderedEnumerable<T> rows) => rows.ThenBy(column.Get, _comparer);

    public string Describe()
    {
        var text = column.Name + (descending ? " DESC" : " ASC");
        return nulls switch
        {
            NullOrdering.First => text + " NULLS FIRST",
            NullOrdering.Last => text + " NULLS LAST",
            _ => text,
        };
    }
}
