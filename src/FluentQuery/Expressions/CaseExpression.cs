using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace FluentQuery;

/// <summary>Expressão CASE em construção (imutável). Os ramos são avaliados na ordem em que foram declarados.</summary>
/// <typeparam name="T">Tipo das linhas avaliadas.</typeparam>
/// <typeparam name="TResult">Tipo do resultado.</typeparam>
[DebuggerDisplay("CASE ({_branches.Count} ramos)")]
public sealed class CaseExpression<T, TResult>
{
    private readonly IReadOnlyList<(Func<T, bool> Condition, TResult Value)> _branches;

    internal CaseExpression() => _branches = [];

    private CaseExpression(IReadOnlyList<(Func<T, bool> Condition, TResult Value)> branches) => _branches = branches;

    /// <summary>WHEN condição THEN valor (condição livre em C#).</summary>
    /// <param name="condition">Condição.</param>
    /// <param name="then">Valor quando a condição é verdadeira.</param>
    /// <returns>Nova expressão.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public CaseExpression<T, TResult> When(Func<T, bool> condition, TResult then)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return new([.. _branches, (condition, then)]);
    }

    /// <summary>WHEN condição THEN valor, usando os operadores do FluentQuery (Where/EqualTo/Like...).</summary>
    /// <param name="build">Monta a condição a partir de uma consulta vazia.</param>
    /// <param name="then">Valor quando a condição é verdadeira.</param>
    /// <returns>Nova expressão.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="build"/> é nulo.</exception>
    public CaseExpression<T, TResult> WhenQuery(Func<Query<T>, Query<T>> build, TResult then)
    {
        ArgumentNullException.ThrowIfNull(build);
        var query = build(Query.From(Array.Empty<T>()));
        return When(query.ToPredicate(), then);
    }

    /// <summary>ELSE valor: encerra o CASE e devolve a função para usar no Select.</summary>
    /// <param name="otherwise">Valor quando nenhum ramo é verdadeiro.</param>
    /// <returns>Função pura e segura para uso concorrente.</returns>
    public Func<T, TResult> Else(TResult otherwise)
    {
        var branches = _branches.ToArray();
        return x => TryEvaluate(branches, x, out var value) ? value : otherwise;
    }

    /// <summary>Encerra o CASE sem ELSE: sem ramo verdadeiro o resultado é ausente (<c>NULL</c>), também para structs.</summary>
    /// <returns>Função que devolve <see cref="Maybe{T}"/>.</returns>
    public Func<T, Maybe<TResult>> End()
    {
        var branches = _branches.ToArray();
        return x => TryEvaluate(branches, x, out var value) ? Maybe<TResult>.Some(value) : Maybe<TResult>.None;
    }

    private static bool TryEvaluate((Func<T, bool> Condition, TResult Value)[] branches, T row, out TResult value)
    {
        foreach (var branch in branches)
        {
            if (branch.Condition(row))
            {
                value = branch.Value;
                return true;
            }
        }

        value = default!;
        return false;
    }
}
