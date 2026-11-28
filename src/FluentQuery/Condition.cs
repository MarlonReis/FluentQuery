using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using FluentQuery.Internal;
using FluentQuery.Internal.Operators;
using FluentQuery.Internal.Predicates;

namespace FluentQuery;

/// <summary>
/// Condição em construção sobre uma coluna: complete com um operador (<c>EqualTo</c>, <c>Between</c>,
/// <c>In</c>, <c>IsNull</c>...) para obter a consulta filtrada.
/// </summary>
/// <remarks>
/// <para>Semântica de <c>NULL</c> (como no SQL): comparações com coluna nula ou ausente nunca são verdadeiras,
/// inclusive com <see cref="Not"/>. Somente <see cref="IsNull"/> e <see cref="IsNotNull"/> testam o nulo.</para>
/// </remarks>
/// <typeparam name="T">Tipo das linhas.</typeparam>
/// <typeparam name="TProp">Tipo da coluna.</typeparam>
[DebuggerDisplay("WHERE {_column.Name,nq} ... (negada: {_negated})")]
public sealed class Condition<T, TProp> : ICondition<T, TProp>
{
    private readonly Query<T> _query;
    private readonly LogicalOperator _op;
    private readonly IColumnAccessor<T, TProp> _column;
    private readonly bool _negated;

    internal Condition(Query<T> query, LogicalOperator op, IColumnAccessor<T, TProp> column, bool negated = false)
    {
        _query = query;
        _op = op;
        _column = column;
        _negated = negated;
    }

    /// <inheritdoc/>
    public FluentQueryOptions Options => _query.Options;

    /// <summary>NOT: nega o operador seguinte (<c>.Not().EqualTo(x)</c> = <c>coluna &lt;&gt; x</c>). Nulos continuam excluídos.</summary>
    /// <returns>A condição negada.</returns>
    public Condition<T, TProp> Not() => new(_query, _op, _column, !_negated);

    /// <summary><c>coluna = valor</c>. <c>= NULL</c> nunca é verdadeiro no SQL: use <see cref="IsNull"/>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> EqualTo(TProp value)
        => value is null ? Never("= NULL") : Satisfies(new EqualOperator<TProp>(value, Comparers<TProp>.Equality));

    /// <summary><c>coluna &lt;&gt; valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> NotEqualTo(TProp value) => Not().EqualTo(value);

    /// <summary><c>coluna &gt; valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> GreaterThan(TProp value) => Compare(ComparisonKind.GreaterThan, value);

    /// <summary><c>coluna &gt;= valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> GreaterThanOrEqualTo(TProp value) => Compare(ComparisonKind.GreaterThanOrEqual, value);

    /// <summary><c>coluna &lt; valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> LessThan(TProp value) => Compare(ComparisonKind.LessThan, value);

    /// <summary><c>coluna &lt;= valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> LessThanOrEqualTo(TProp value) => Compare(ComparisonKind.LessThanOrEqual, value);

    /// <summary><c>coluna BETWEEN low AND high</c> (inclusivo; com <c>low &gt; high</c> nada é verdadeiro, como no SQL).</summary>
    /// <param name="low">Limite inferior.</param>
    /// <param name="high">Limite superior.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> Between(TProp low, TProp high)
        => low is null || high is null
            ? Never("BETWEEN NULL")
            : Satisfies(new BetweenOperator<TProp>(low, high, Comparers<TProp>.Default));

    /// <summary><c>coluna IN (v1, v2, ...)</c>.</summary>
    /// <param name="values">Valores aceitos.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="values"/> é nulo.</exception>
    public Query<T> In(params TProp[] values) => In((IEnumerable<TProp>)values);

    /// <summary><c>coluna IN (...)</c> sobre uma sequência.</summary>
    /// <remarks>
    /// A sequência é materializada <b>agora</b>, na construção da consulta. Com <see cref="Not"/>
    /// (<c>NOT IN</c>), uma lista que contém <see langword="null"/> nunca é verdadeira, como no SQL.
    /// </remarks>
    /// <param name="values">Valores aceitos.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="values"/> é nulo.</exception>
    public Query<T> In(IEnumerable<TProp> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var list = values.ToList();
        if (_negated && list.Exists(v => v is null))
        {
            return Never("NOT IN (..., NULL)");
        }

        return Satisfies(new InOperator<TProp>(list.Where(v => v is not null).ToList(), Comparers<TProp>.Equality));
    }

    /// <summary><c>coluna IS NULL</c> (verdadeiro também quando o caminho passa por um objeto nulo). Com <see cref="Not"/>: <c>IS NOT NULL</c>.</summary>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> IsNull() => _query.Combine(_op, new NullPredicate<T, TProp>(_column, _negated));

    /// <summary><c>coluna IS NOT NULL</c>.</summary>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> IsNotNull() => Not().IsNull();

    /// <summary><c>coluna = outra_coluna</c>.</summary>
    /// <param name="other">Outra coluna da mesma linha.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> EqualToColumn(Expression<Func<T, TProp>> other)
        => CompareColumns(other, static (a, b) => Comparers<TProp>.Equality.Equals(a, b), "=");

    /// <summary><c>coluna &lt;&gt; outra_coluna</c>.</summary>
    /// <param name="other">Outra coluna da mesma linha.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> NotEqualToColumn(Expression<Func<T, TProp>> other) => Not().EqualToColumn(other);

    /// <summary><c>coluna &gt; outra_coluna</c>.</summary>
    /// <param name="other">Outra coluna da mesma linha.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> GreaterThanColumn(Expression<Func<T, TProp>> other)
        => CompareColumns(other, static (a, b) => Comparers<TProp>.Default.Compare(a, b) > 0, ">");

    /// <summary><c>coluna &lt; outra_coluna</c>.</summary>
    /// <param name="other">Outra coluna da mesma linha.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> LessThanColumn(Expression<Func<T, TProp>> other)
        => CompareColumns(other, static (a, b) => Comparers<TProp>.Default.Compare(a, b) < 0, "<");

    /// <inheritdoc/>
    public Query<T> Satisfies(IValueOperator<TProp> op)
    {
        ArgumentNullException.ThrowIfNull(op);
        return _query.Combine(_op, new ColumnPredicate<T, TProp>(_column, op, _negated));
    }

    /// <inheritdoc/>
    public Query<T> Satisfies(Func<TProp, bool> test)
    {
        ArgumentNullException.ThrowIfNull(test);
        return Satisfies(new DelegateOperator<TProp>(test, "satisfaz <teste C#>"));
    }

    private Query<T> Compare(ComparisonKind kind, TProp value)
        => value is null
            ? Never(ComparisonOperator<TProp>.Symbol(kind) + " NULL")
            : Satisfies(new ComparisonOperator<TProp>(kind, value, Comparers<TProp>.Default));

    private Query<T> CompareColumns(Expression<Func<T, TProp>> other, Func<TProp, TProp, bool> relation, string symbol)
        => _query.Combine(_op, new ColumnComparisonPredicate<T, TProp>(_column, _query.Column(other), relation, symbol, _negated));

    private Query<T> Never(string description)
        => _query.Combine(_op, new FalsePredicate<T>($"{_column.Name} {description} (nunca verdadeiro)"));
}
