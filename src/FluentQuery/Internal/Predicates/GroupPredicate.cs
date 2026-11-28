using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary><c>( ... )</c>: grupo explícito.</summary>
internal sealed class GroupPredicate<T>(IPredicate<T> inner) : IPredicate<T>
{
    public IPredicate<T> Inner { get; } = inner;

    public bool Evaluate(T row) => Inner.Evaluate(row);

    public string Describe() => $"({Inner.Describe()})";
}
