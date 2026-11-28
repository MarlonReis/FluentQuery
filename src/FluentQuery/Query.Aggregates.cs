using System;
using System.Linq.Expressions;
using System.Numerics;
using FluentQuery.Internal.Aggregation;

namespace FluentQuery;

// Agregações (executam a consulta). Seguem o SQL: valores nulos/ausentes são ignorados.
public sealed partial class Query<T>
{
    /// <summary>Agrega os valores não nulos de uma coluna com qualquer <see cref="IAggregator{TValue, TResult}"/>.</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <typeparam name="TResult">Tipo do resultado.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <param name="aggregator">Agregação (por exemplo, <see cref="Aggregators.Sum{TNumber}"/> ou uma sua).</param>
    /// <returns>Resultado da agregação.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    public TResult Aggregate<TProp, TResult>(Expression<Func<T, TProp>> column, IAggregator<TProp, TResult> aggregator)
    {
        ArgumentNullException.ThrowIfNull(aggregator);
        var accessor = Column(column);
        var accumulator = aggregator.CreateAccumulator();

        foreach (var row in AsEnumerable())
        {
            var value = accessor.Get(row);
            if (value.HasValue)
            {
                accumulator.Add(value.Value);
            }
        }

        return accumulator.Result;
    }

    /// <summary>Agrega as próprias linhas (por exemplo, <c>COUNT(*)</c> ou uma agregação sobre a linha inteira).</summary>
    /// <typeparam name="TResult">Tipo do resultado.</typeparam>
    /// <param name="aggregator">Agregação.</param>
    /// <returns>Resultado da agregação.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="aggregator"/> é nulo.</exception>
    public TResult Aggregate<TResult>(IAggregator<T, TResult> aggregator)
    {
        ArgumentNullException.ThrowIfNull(aggregator);
        var accumulator = aggregator.CreateAccumulator();

        foreach (var row in AsEnumerable())
        {
            accumulator.Add(row);
        }

        return accumulator.Result;
    }

    /// <summary>SUM(col). Devolve <see langword="null"/> quando não há valores (conjunto vazio ou só nulos), como no SQL.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A soma, ou <see langword="null"/>.</returns>
    /// <exception cref="OverflowException">Quando a soma estoura o tipo.</exception>
    public TNumber? Sum<TNumber>(Expression<Func<T, TNumber>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, Aggregators.Sum<TNumber>());

    /// <summary>SUM(col) para colunas anuláveis. Devolve <see langword="null"/> quando não há valores.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A soma, ou <see langword="null"/>.</returns>
    /// <exception cref="OverflowException">Quando a soma estoura o tipo.</exception>
    public TNumber? Sum<TNumber>(Expression<Func<T, TNumber?>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, new NullableAdapter<TNumber, TNumber?>(Aggregators.Sum<TNumber>()));

    /// <summary><c>COALESCE(SUM(col), 0)</c>: devolve zero quando não há valores.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A soma, ou zero.</returns>
    /// <exception cref="OverflowException">Quando a soma estoura o tipo.</exception>
    public TNumber SumOrZero<TNumber>(Expression<Func<T, TNumber>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, Aggregators.SumOrZero<TNumber>());

    /// <summary><c>COALESCE(SUM(col), 0)</c> para colunas anuláveis.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A soma, ou zero.</returns>
    /// <exception cref="OverflowException">Quando a soma estoura o tipo.</exception>
    public TNumber SumOrZero<TNumber>(Expression<Func<T, TNumber?>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, new NullableAdapter<TNumber, TNumber>(Aggregators.SumOrZero<TNumber>()));

    /// <summary>
    /// AVG(col) no mesmo tipo da coluna (decimal e double mantêm a precisão; em inteiros a divisão é
    /// inteira, como no T-SQL). Devolve null quando não há valores.
    /// </summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A média, ou <see langword="null"/>.</returns>
    public TNumber? Average<TNumber>(Expression<Func<T, TNumber>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, Aggregators.Average<TNumber>());

    /// <summary>AVG(col) para colunas anuláveis.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A média, ou <see langword="null"/>.</returns>
    public TNumber? Average<TNumber>(Expression<Func<T, TNumber?>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, new NullableAdapter<TNumber, TNumber?>(Aggregators.Average<TNumber>()));

    /// <summary>AVG(col) como double (média fracionária também para inteiros).</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A média, ou <see langword="null"/>.</returns>
    public double? AverageAsDouble<TNumber>(Expression<Func<T, TNumber>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, Aggregators.AverageAsDouble<TNumber>());

    /// <summary>AVG(col) como double para colunas anuláveis.</summary>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>A média, ou <see langword="null"/>.</returns>
    public double? AverageAsDouble<TNumber>(Expression<Func<T, TNumber?>> column) where TNumber : struct, INumber<TNumber>
        => Aggregate(column, new NullableAdapter<TNumber, double?>(Aggregators.AverageAsDouble<TNumber>()));

    /// <summary>MIN(col): menor valor não nulo (HasValue = false quando não há valores).</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>O menor valor.</returns>
    public Maybe<TProp> Min<TProp>(Expression<Func<T, TProp>> column) => Aggregate(column, Aggregators.Min<TProp>());

    /// <summary>MAX(col): maior valor não nulo (HasValue = false quando não há valores).</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>O maior valor.</returns>
    public Maybe<TProp> Max<TProp>(Expression<Func<T, TProp>> column) => Aggregate(column, Aggregators.Max<TProp>());

    /// <summary>COUNT(col): conta apenas os valores não nulos.</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>Quantidade de valores não nulos.</returns>
    public int CountNotNull<TProp>(Expression<Func<T, TProp>> column) => Aggregate(column, Aggregators.Count<TProp>());

    /// <summary>COUNT(DISTINCT col).</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>Quantidade de valores distintos não nulos.</returns>
    public int CountDistinct<TProp>(Expression<Func<T, TProp>> column) => Aggregate(column, Aggregators.CountDistinct<TProp>());
}
