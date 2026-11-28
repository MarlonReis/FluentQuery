using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary><c>coluna IS [NOT] NULL</c> (inclui caminho ausente).</summary>
internal sealed class NullPredicate<T, TProp>(IColumnAccessor<T, TProp> column, bool negated) : IPredicate<T>
{
    public bool Evaluate(T row) => column.Get(row).IsNullOrMissing != negated;

    public string Describe() => negated ? $"{column.Name} IS NOT NULL" : $"{column.Name} IS NULL";
}
