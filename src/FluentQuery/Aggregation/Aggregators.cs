using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FluentQuery.Internal;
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

    /// <summary><c>COUNT(*)</c>: conta linhas (use com <c>Query&lt;T&gt;.Aggregate(aggregator)</c>).</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<T, int> CountRows<T>() => new FoldAggregator<T, int, int>(static () => 0, static (n, _) => checked(n + 1), static n => n);

    /// <summary>
    /// <c>STRING_AGG(valor, separador [ORDER BY valor])</c>: junta os textos não nulos; <see langword="null"/> para conjunto vazio.
    /// </summary>
    /// <param name="separator">Separador.</param>
    /// <param name="order">Ordem dos valores (<c>ORDER BY</c> dentro da agregação); padrão: ordem de chegada.</param>
    /// <returns>O agregador.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="separator"/> é nulo.</exception>
    public static IAggregator<string?, string?> StringAgg(string separator, IComparer<string?>? order = null)
    {
        ArgumentNullException.ThrowIfNull(separator);
        return new CollectingAggregator<string?, string?>(values => values.Count == 0 ? null
            : string.Join(separator, order is null ? values : values.Order(order)));
    }

    /// <summary><c>ARRAY_AGG(valor)</c> dos valores não nulos, na ordem de chegada; <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TValue, IReadOnlyList<TValue>?> ArrayAgg<TValue>()
        => new CollectingAggregator<TValue, IReadOnlyList<TValue>?>(static values => values.Count == 0 ? null : values.ToArray());

    /// <summary><c>BOOL_AND(valor)</c> / <c>EVERY</c>: verdadeiro se todos são verdadeiros; <see langword="null"/> para conjunto vazio.</summary>
    /// <returns>O agregador.</returns>
    public static IAggregator<bool, bool?> BoolAnd() => new FoldAggregator<bool, bool?, bool?>(static () => null, static (acc, v) => (acc ?? true) && v, static acc => acc);

    /// <summary><c>BOOL_OR(valor)</c>: verdadeiro se algum é verdadeiro; <see langword="null"/> para conjunto vazio.</summary>
    /// <returns>O agregador.</returns>
    public static IAggregator<bool, bool?> BoolOr() => new FoldAggregator<bool, bool?, bool?>(static () => null, static (acc, v) => (acc ?? false) || v, static acc => acc);

    /// <summary><c>VAR_SAMP(valor)</c>: variância amostral (divide por n − 1); <see langword="null"/> com menos de 2 valores.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, double?> VarianceSample<TNumber>() where TNumber : INumber<TNumber> => Moments<TNumber>(m => m.Variance(sample: true));

    /// <summary><c>VAR_POP(valor)</c>: variância populacional (divide por n); <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, double?> VariancePopulation<TNumber>() where TNumber : INumber<TNumber> => Moments<TNumber>(m => m.Variance(sample: false));

    /// <summary><c>STDDEV_SAMP(valor)</c>: desvio-padrão amostral; <see langword="null"/> com menos de 2 valores.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, double?> StdDevSample<TNumber>() where TNumber : INumber<TNumber>
        => Moments<TNumber>(m => m.Variance(sample: true) is { } v ? Math.Sqrt(v) : null);

    /// <summary><c>STDDEV_POP(valor)</c>: desvio-padrão populacional; <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, double?> StdDevPopulation<TNumber>() where TNumber : INumber<TNumber>
        => Moments<TNumber>(m => m.Variance(sample: false) is { } v ? Math.Sqrt(v) : null);

    /// <summary><c>PERCENTILE_CONT(fração) WITHIN GROUP (ORDER BY valor)</c>: percentil com interpolação linear.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="fraction">Fração entre 0 e 1 (0,5 = mediana).</param>
    /// <returns>O agregador (<see langword="null"/> para conjunto vazio).</returns>
    /// <exception cref="ArgumentOutOfRangeException">Quando a fração está fora de [0, 1].</exception>
    public static IAggregator<TNumber, double?> PercentileCont<TNumber>(double fraction) where TNumber : INumber<TNumber>
    {
        CheckFraction(fraction);
        return new CollectingAggregator<TNumber, double?>(values => Statistics.PercentileCont(values, fraction));
    }

    /// <summary><c>PERCENTILE_DISC(fração) WITHIN GROUP (ORDER BY valor)</c>: o primeiro valor cuja posição acumulada alcança a fração.</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <param name="fraction">Fração entre 0 e 1.</param>
    /// <param name="comparer">Ordem dos valores; padrão: ordinal para texto.</param>
    /// <returns>O agregador (<see cref="Maybe{T}.None"/> para conjunto vazio).</returns>
    /// <exception cref="ArgumentOutOfRangeException">Quando a fração está fora de [0, 1].</exception>
    public static IAggregator<TValue, Maybe<TValue>> PercentileDisc<TValue>(double fraction, IComparer<TValue>? comparer = null)
    {
        CheckFraction(fraction);
        var order = comparer ?? Comparers<TValue>.Default;
        return new CollectingAggregator<TValue, Maybe<TValue>>(values => Statistics.PercentileDisc(values, fraction, order));
    }

    /// <summary><c>MEDIAN(valor)</c> = <c>PERCENTILE_CONT(0.5)</c>.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <returns>O agregador (<see langword="null"/> para conjunto vazio).</returns>
    public static IAggregator<TNumber, double?> Median<TNumber>() where TNumber : INumber<TNumber> => PercentileCont<TNumber>(0.5);

    /// <summary><c>MODE() WITHIN GROUP (ORDER BY valor)</c>: o valor mais frequente (no empate, o menor).</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <param name="comparer">Ordem usada no desempate; padrão: ordinal para texto.</param>
    /// <returns>O agregador (<see cref="Maybe{T}.None"/> para conjunto vazio).</returns>
    public static IAggregator<TValue, Maybe<TValue>> Mode<TValue>(IComparer<TValue>? comparer = null)
    {
        var order = comparer ?? Comparers<TValue>.Default;
        return new CollectingAggregator<TValue, Maybe<TValue>>(values => Statistics.Mode(values, Comparers<TValue>.Equality, order));
    }

    /// <summary><c>ANY_VALUE(valor)</c>: o primeiro valor não nulo que chegou.</summary>
    /// <typeparam name="TValue">Tipo dos valores.</typeparam>
    /// <returns>O agregador (<see cref="Maybe{T}.None"/> para conjunto vazio).</returns>
    public static IAggregator<TValue, Maybe<TValue>> AnyValue<TValue>()
        => new FoldAggregator<TValue, Maybe<TValue>, Maybe<TValue>>(static () => Maybe<TValue>.None, static (acc, v) => acc.HasValue ? acc : Maybe<TValue>.Some(v), static acc => acc);

    /// <summary><c>BIT_AND(valor)</c>; <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TNumber">Tipo inteiro.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, TNumber?> BitAnd<TNumber>() where TNumber : struct, IBinaryInteger<TNumber>
        => new FoldAggregator<TNumber, TNumber?, TNumber?>(static () => null, static (acc, v) => acc is { } a ? a & v : v, static acc => acc);

    /// <summary><c>BIT_OR(valor)</c>; <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TNumber">Tipo inteiro.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, TNumber?> BitOr<TNumber>() where TNumber : struct, IBinaryInteger<TNumber>
        => new FoldAggregator<TNumber, TNumber?, TNumber?>(static () => null, static (acc, v) => acc is { } a ? a | v : v, static acc => acc);

    /// <summary><c>BIT_XOR(valor)</c>; <see langword="null"/> para conjunto vazio.</summary>
    /// <typeparam name="TNumber">Tipo inteiro.</typeparam>
    /// <returns>O agregador.</returns>
    public static IAggregator<TNumber, TNumber?> BitXor<TNumber>() where TNumber : struct, IBinaryInteger<TNumber>
        => new FoldAggregator<TNumber, TNumber?, TNumber?>(static () => null, static (acc, v) => acc is { } a ? a ^ v : v, static acc => acc);

    private static FoldAggregator<TNumber, Statistics.Moments, double?> Moments<TNumber>(Func<Statistics.Moments, double?> result)
        where TNumber : INumber<TNumber>
        => new(static () => default, static (m, v) => m.Add(double.CreateChecked(v)), result);

    private static void CheckFraction(double fraction)
    {
        if (fraction is < 0 or > 1 || double.IsNaN(fraction))
        {
            throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "A fração do percentil deve estar entre 0 e 1.");
        }
    }
}
