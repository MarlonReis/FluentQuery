using System.Collections.Generic;
using System.Numerics;
using FluentQuery.Internal.Aggregation;

namespace FluentQuery;

/// <summary>Agregações prontas do SQL, para usar com <c>Query&lt;T&gt;.Aggregate</c> ou como base de novas agregações.</summary>
public static class Aggregators
{
    /// <summary>
    /// <c>SUM</c>: <see langword="null"/> para conjunto vazio (ou só de nulos), como no SQL. Estouro lança
    /// <see cref="System.OverflowException"/>. Para zero no conjunto vazio, use <see cref="SumOrZero{TNumber}"/>.
    /// </summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, TNumber?> Sum<TNumber>() where TNumber : struct, INumber<TNumber> => SumAggregator<TNumber>.Instance;

    /// <summary>
    /// <c>COALESCE(SUM(coluna), 0)</c>: zero para conjunto vazio. Estouro lança <see cref="System.OverflowException"/>.
    /// </summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, TNumber> SumOrZero<TNumber>() where TNumber : INumber<TNumber> => SumOrZeroAggregator<TNumber>.Instance;

    /// <summary><c>AVG</c> no tipo da coluna (divisão inteira para inteiros, como no T-SQL); <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, TNumber?> Average<TNumber>() where TNumber : struct, INumber<TNumber> => AverageAggregator<TNumber>.Instance;

    /// <summary><c>AVG</c> como <see cref="double"/> (média fracionária também para inteiros); <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, double?> AverageAsDouble<TNumber>() where TNumber : INumber<TNumber> => AverageAsDoubleAggregator<TNumber>.Instance;

    /// <summary><c>MIN</c>: <see cref="Maybe{T}.None"/> para conjunto vazio.</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <param name="comparer">Comparador (COLLATE); padrão: ordinal para texto.</param>
    /// <returns>O agregador.</returns>
    public static IAggregator<TValue, Maybe<TValue>> Min<TValue>(IComparer<TValue>? comparer = null) => new ExtremeAggregator<TValue>(-1, comparer);

    /// <summary><c>MAX</c>: <see cref="Maybe{T}.None"/> para conjunto vazio.</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <param name="comparer">Comparador (COLLATE); padrão: ordinal para texto.</param>
    /// <returns>O agregador.</returns>
    public static IAggregator<TValue, Maybe<TValue>> Max<TValue>(IComparer<TValue>? comparer = null) => new ExtremeAggregator<TValue>(1, comparer);

    /// <summary><c>COUNT(coluna)</c>: conta valores não nulos.</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TValue, int> Count<TValue>() => CountAggregator<TValue>.Instance;

    /// <summary><c>COUNT(DISTINCT coluna)</c>.</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <param name="comparer">Comparador de igualdade; padrão: ordinal para texto.</param>
    /// <returns>O agregador.</returns>
    public static IAggregator<TValue, int> CountDistinct<TValue>(IEqualityComparer<TValue>? comparer = null) => new CountDistinctAggregator<TValue>(comparer);
}
