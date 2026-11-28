using System;
using System.Collections.Generic;
using System.Linq;
using FluentQuery.Internal;
using FluentQuery.Internal.Predicates;

namespace FluentQuery;

// EXISTS / NOT EXISTS: subconsulta correlacionada que recebe a linha atual e devolve uma sequência.
//   .WhereExists(f => vendas.AsQuery().Where(v => v.FuncionarioId).EqualTo(f.Id))
public sealed partial class Query<T>
{
    /// <summary>AND EXISTS (subconsulta correlacionada).</summary>
    /// <typeparam name="TOther">Tipo das linhas da subconsulta.</typeparam>
    /// <param name="subquery">Subconsulta que recebe a linha atual.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="subquery"/> é nulo.</exception>
    public Query<T> WhereExists<TOther>(Func<T, IEnumerable<TOther>> subquery) => Exists(LogicalOperator.And, subquery, negate: false);

    /// <summary>AND NOT EXISTS (subconsulta correlacionada).</summary>
    /// <typeparam name="TOther">Tipo das linhas da subconsulta.</typeparam>
    /// <param name="subquery">Subconsulta que recebe a linha atual.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="subquery"/> é nulo.</exception>
    public Query<T> WhereNotExists<TOther>(Func<T, IEnumerable<TOther>> subquery) => Exists(LogicalOperator.And, subquery, negate: true);

    /// <summary>OR EXISTS (subconsulta correlacionada).</summary>
    /// <typeparam name="TOther">Tipo das linhas da subconsulta.</typeparam>
    /// <param name="subquery">Subconsulta que recebe a linha atual.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="subquery"/> é nulo.</exception>
    public Query<T> OrExists<TOther>(Func<T, IEnumerable<TOther>> subquery) => Exists(LogicalOperator.Or, subquery, negate: false);

    /// <summary>OR NOT EXISTS (subconsulta correlacionada).</summary>
    /// <typeparam name="TOther">Tipo das linhas da subconsulta.</typeparam>
    /// <param name="subquery">Subconsulta que recebe a linha atual.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="subquery"/> é nulo.</exception>
    public Query<T> OrNotExists<TOther>(Func<T, IEnumerable<TOther>> subquery) => Exists(LogicalOperator.Or, subquery, negate: true);

    private Query<T> Exists<TOther>(LogicalOperator op, Func<T, IEnumerable<TOther>> subquery, bool negate)
    {
        ArgumentNullException.ThrowIfNull(subquery);
        return negate
            ? Combine(op, new DelegatePredicate<T>(x => !subquery(x).Any(), "NOT EXISTS (subconsulta)"))
            : Combine(op, new DelegatePredicate<T>(x => subquery(x).Any(), "EXISTS (subconsulta)"));
    }
}
