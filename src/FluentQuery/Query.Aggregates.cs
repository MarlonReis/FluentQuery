using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Numerics;
using FluentQuery.Internal.Aggregation;
using FluentQuery.Internal.Predicates;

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
        => AggregateRows(AsEnumerable(), column, aggregator);

    /// <summary>Como <see cref="Aggregate{TProp, TResult}(Expression{Func{T, TProp}}, IAggregator{TProp, TResult})"/>, para colunas anuláveis (<c>decimal?</c> com <c>Aggregators.Sum&lt;decimal&gt;()</c>).</summary>
    /// <typeparam name="TProp">Tipo da coluna, sem o <c>?</c>.</typeparam>
    /// <typeparam name="TResult">Tipo do resultado.</typeparam>
    /// <param name="column">Coluna anulável.</param>
    /// <param name="aggregator">Agregação sobre os valores não nulos.</param>
    /// <returns>Resultado da agregação.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    public TResult Aggregate<TProp, TResult>(Expression<Func<T, TProp?>> column, IAggregator<TProp, TResult> aggregator)
        where TProp : struct
        => AggregateRows(AsEnumerable(), column, new NullableAdapter<TProp, TResult>(aggregator ?? throw new ArgumentNullException(nameof(aggregator))));

    /// <summary>Como o <c>Aggregate</c> com <c>FILTER</c>, para colunas anuláveis.</summary>
    /// <typeparam name="TProp">Tipo da coluna, sem o <c>?</c>.</typeparam>
    /// <typeparam name="TResult">Tipo do resultado.</typeparam>
    /// <param name="column">Coluna anulável.</param>
    /// <param name="aggregator">Agregação sobre os valores não nulos.</param>
    /// <param name="filter">Condição do <c>FILTER</c>.</param>
    /// <returns>Resultado da agregação.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    public TResult Aggregate<TProp, TResult>(Expression<Func<T, TProp?>> column, IAggregator<TProp, TResult> aggregator, Func<Query<T>, Query<T>> filter)
        where TProp : struct
        => Aggregate(column, new NullableAdapter<TProp, TResult>(aggregator ?? throw new ArgumentNullException(nameof(aggregator))), filter);

    private TResult AggregateRows<TProp, TResult>(IEnumerable<T> rows, Expression<Func<T, TProp>> column, IAggregator<TProp, TResult> aggregator)
    {
        ArgumentNullException.ThrowIfNull(aggregator);
        var accessor = Column(column);
        var accumulator = aggregator.CreateAccumulator();

        foreach (var row in rows)
        {
            var value = accessor.Get(row);
            if (value.HasValue)
            {
                accumulator.Add(value.Value);
            }
        }

        return accumulator.Result;
    }

    /// <summary>
    /// <c>agregação(coluna) FILTER (WHERE condição)</c>: agrega só as linhas em que a condição é <c>TRUE</c>
    /// (a condição usa a mesma linguagem do <c>WHERE</c>, com lógica de três valores).
    /// </summary>
    /// <example>
    /// <code>
    /// var folhaTi = q.Aggregate(f =&gt; f.Salario, Aggregators.Sum&lt;decimal&gt;(), w =&gt; w.Where(f =&gt; f.Departamento!.Nome).EqualTo("TI"));
    /// </code>
    /// </example>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <typeparam name="TResult">Tipo do resultado.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <param name="aggregator">Agregação.</param>
    /// <param name="filter">Condição do <c>FILTER</c>, montada a partir de uma consulta vazia.</param>
    /// <returns>Resultado da agregação.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    /// <exception cref="ArgumentException">Quando <paramref name="filter"/> usa algo além de condições (ORDER BY, paginação, projeção).</exception>
    public TResult Aggregate<TProp, TResult>(Expression<Func<T, TProp>> column, IAggregator<TProp, TResult> aggregator, Func<Query<T>, Query<T>> filter)
    {
        var keep = PredicateCombiner.ToFunc(BuildCondition(filter, nameof(filter)));

        // O FILTER vale para a consulta inteira: não pode entrar na árvore do WHERE, onde a precedência
        // do AND o ligaria só ao último termo de um OR.
        return AggregateRows(AsEnumerable().Where(keep), column, aggregator);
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
