using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary>Predicado livre em C# (<c>Filter</c>, <c>EXISTS</c>).</summary>
internal sealed class DelegatePredicate<T>(Func<T, bool> predicate, string description) : IPredicate<T>
{
    public bool Evaluate(T row) => predicate(row);

    public string Describe() => description;
}
