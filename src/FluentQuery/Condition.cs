using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;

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
[DebuggerDisplay("Condition<{typeof(T).Name,nq}, {typeof(TProp).Name,nq}> (negada: {_negated})")]
public sealed class Condition<T, TProp> : ICondition<T, TProp>
{
    private readonly Query<T> _query;
    private readonly LogicalOperator _op;
    private readonly Func<T, Maybe<TProp>> _get;
    private readonly bool _negated;

    internal Condition(Query<T> query, LogicalOperator op, Func<T, Maybe<TProp>> get, bool negated = false)
    {
        _query = query;
        _op = op;
        _get = get;
        _negated = negated;
    }

    /// <summary>NOT: nega o operador seguinte (<c>.Not().EqualTo(x)</c> = <c>coluna &lt;&gt; x</c>). Nulos continuam excluídos.</summary>
    /// <returns>A condição negada.</returns>
    public Condition<T, TProp> Not() => new(_query, _op, _get, !_negated);

    /// <summary><c>coluna = valor</c>. <c>= NULL</c> nunca é verdadeiro no SQL: use <see cref="IsNull"/>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> EqualTo(TProp value) => value is null ? Never() : Satisfies(v => Comparers<TProp>.Equality.Equals(v, value));

    /// <summary><c>coluna &lt;&gt; valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> NotEqualTo(TProp value) => Not().EqualTo(value);

    /// <summary><c>coluna &gt; valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> GreaterThan(TProp value) => CompareWith(value, c => c > 0);

    /// <summary><c>coluna &gt;= valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> GreaterThanOrEqualTo(TProp value) => CompareWith(value, c => c >= 0);

    /// <summary><c>coluna &lt; valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> LessThan(TProp value) => CompareWith(value, c => c < 0);

    /// <summary><c>coluna &lt;= valor</c>.</summary>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> LessThanOrEqualTo(TProp value) => CompareWith(value, c => c <= 0);

    /// <summary><c>coluna BETWEEN low AND high</c> (inclusivo; com <c>low &gt; high</c> nada é verdadeiro, como no SQL).</summary>
    /// <param name="low">Limite inferior.</param>
    /// <param name="high">Limite superior.</param>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> Between(TProp low, TProp high)
    {
        if (low is null || high is null)
        {
            return Never();
        }

        var comparer = Comparers<TProp>.Default;
        return Satisfies(v => comparer.Compare(v, low) >= 0 && comparer.Compare(v, high) <= 0);
    }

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
        var hasNull = list.Exists(v => v is null);
        var set = new HashSet<TProp>(list.Where(v => v is not null), Comparers<TProp>.Equality);

        if (_negated && hasNull)
        {
            return Never();
        }

        return Satisfies(set.Contains);
    }

    /// <summary><c>coluna IS NULL</c> (verdadeiro também quando o caminho passa por um objeto nulo). Com <see cref="Not"/>: <c>IS NOT NULL</c>.</summary>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> IsNull()
    {
        var get = _get;
        var negated = _negated;
        return _query.Combine(_op, x => get(x).IsNullOrMissing != negated);
    }

    /// <summary><c>coluna IS NOT NULL</c>.</summary>
    /// <returns>A consulta com a condição.</returns>
    public Query<T> IsNotNull() => Not().IsNull();

    /// <summary><c>coluna = outra_coluna</c>.</summary>
    /// <param name="other">Outra coluna da mesma linha.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> EqualToColumn(Expression<Func<T, TProp>> other)
        => CompareColumns(other, (a, b) => Comparers<TProp>.Equality.Equals(a, b));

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
        => CompareColumns(other, (a, b) => Comparers<TProp>.Default.Compare(a, b) > 0);

    /// <summary><c>coluna &lt; outra_coluna</c>.</summary>
    /// <param name="other">Outra coluna da mesma linha.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="other"/> é nulo.</exception>
    public Query<T> LessThanColumn(Expression<Func<T, TProp>> other)
        => CompareColumns(other, (a, b) => Comparers<TProp>.Default.Compare(a, b) < 0);

    /// <summary>
    /// Ponto de extensão: aplica um teste sobre o valor não nulo da coluna. Valores nulos ou ausentes
    /// nunca satisfazem o teste, nem quando negado (semântica SQL).
    /// </summary>
    /// <param name="test">Teste sobre o valor (nunca recebe nulo).</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="test"/> é nulo.</exception>
    public Query<T> Satisfies(Func<TProp, bool> test)
    {
        ArgumentNullException.ThrowIfNull(test);

        var get = _get;
        var negated = _negated;

        return _query.Combine(_op, x =>
        {
            var value = get(x);
            return value.HasValue && test(value.Value) != negated;
        });
    }

    private Query<T> CompareWith(TProp value, Func<int, bool> accept)
    {
        if (value is null)
        {
            return Never();
        }

        var comparer = Comparers<TProp>.Default;
        return Satisfies(v => accept(comparer.Compare(v, value)));
    }

    private Query<T> CompareColumns(Expression<Func<T, TProp>> other, Func<TProp, TProp, bool> test)
    {
        var right = MemberPath.Compile(other);
        var get = _get;
        var negated = _negated;

        return _query.Combine(_op, x =>
        {
            var a = get(x);
            var b = right(x);
            return a.HasValue && b.HasValue && test(a.Value, b.Value) != negated;
        });
    }

    private Query<T> Never() => _query.Combine(_op, static _ => false);
}
