using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary><c>a OR b</c>.</summary>
internal sealed class OrPredicate<T>(IPredicate<T> left, IPredicate<T> right) : IPredicate<T>
{
    public bool Evaluate(T row) => left.Evaluate(row) || right.Evaluate(row);

    public string Describe() => $"{left.Describe()} OR {right.Describe()}";
}
