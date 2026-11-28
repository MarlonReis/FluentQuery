using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary><c>coluna operador</c>: nulos nunca satisfazem, nem negados (semântica SQL).</summary>
internal sealed class ColumnPredicate<T, TProp>(IColumnAccessor<T, TProp> column, IValueOperator<TProp> op, bool negated) : IPredicate<T>
{
    public bool Evaluate(T row)
    {
        var value = column.Get(row);
        return value.HasValue && op.Test(value.Value) != negated;
    }

    public string Describe() => negated ? $"NOT {column.Name} {op.Describe()}" : $"{column.Name} {op.Describe()}";
}
