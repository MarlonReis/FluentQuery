using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary><c>NOT ( ... )</c>.</summary>
internal sealed class NotPredicate<T>(IPredicate<T> inner) : IPredicate<T>
{
    public bool Evaluate(T row) => !inner.Evaluate(row);

    public string Describe() => $"NOT ({inner.Describe()})";
}
