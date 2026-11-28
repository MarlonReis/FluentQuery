using System;
using FluentQuery.Internal.Operators;

namespace FluentQuery;

/// <summary>Operadores para colunas booleanas (<c>IS TRUE</c> / <c>IS FALSE</c>).</summary>
public static class BoolConditionExtensions
{
    /// <summary><c>coluna IS TRUE</c>; aceita uma expressão booleana: <c>Where(e =&gt; e.Idade &gt; 18).IsTrue()</c>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna booleana.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public static Query<T> IsTrue<T>(this ICondition<T, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Satisfies(new DelegateOperator<bool>(static v => v, "IS TRUE"));
    }

    /// <summary><c>coluna IS FALSE</c>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna booleana.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public static Query<T> IsFalse<T>(this ICondition<T, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Satisfies(new DelegateOperator<bool>(static v => !v, "IS FALSE"));
    }
}
