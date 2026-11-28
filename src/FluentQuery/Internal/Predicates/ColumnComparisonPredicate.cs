using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary><c>coluna operador outra_coluna</c>.</summary>
internal sealed class ColumnComparisonPredicate<T, TProp>(
    IColumnAccessor<T, TProp> left,
    IColumnAccessor<T, TProp> right,
    Func<TProp, TProp, bool> relation,
    string symbol,
    bool negated) : IPredicate<T>
{
    public bool Evaluate(T row)
    {
        var a = left.Get(row);
        var b = right.Get(row);
        return a.HasValue && b.HasValue && relation(a.Value, b.Value) != negated;
    }

    public string Describe() => negated ? $"NOT {left.Name} {symbol} {right.Name}" : $"{left.Name} {symbol} {right.Name}";
}
