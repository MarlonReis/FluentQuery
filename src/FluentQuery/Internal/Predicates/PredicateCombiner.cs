using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary>Combina predicados com o conectivo pedido.</summary>
internal static class PredicateCombiner
{
    public static IPredicate<T> Combine<T>(IPredicate<T>? current, LogicalOperator op, IPredicate<T> next)
        => current is null ? next : op == LogicalOperator.And ? new AndPredicate<T>(current, next) : new OrPredicate<T>(current, next);

    public static Func<T, bool> ToFunc<T>(IPredicate<T>? predicate)
        => predicate is null ? static _ => true : predicate.Evaluate;
}
