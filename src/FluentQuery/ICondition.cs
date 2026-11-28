using System;

namespace FluentQuery;

/// <summary>
/// Contrato mínimo para criar operadores de coluna por extensão (princípio aberto/fechado):
/// basta testar o valor não nulo com <see cref="Satisfies(IValueOperator{TProp})"/>.
/// </summary>
/// <remarks>
/// <typeparamref name="TProp"/> é covariante para que uma extensão escrita para <c>ICondition&lt;T, string?&gt;</c>
/// aceite colunas <c>string</c> e <c>string?</c> sem avisos de nulidade.
/// </remarks>
/// <typeparam name="T">Tipo das linhas.</typeparam>
/// <typeparam name="TProp">Tipo da coluna.</typeparam>
public interface ICondition<T, out TProp>
{
    /// <summary>Opções da consulta (relógio, timeout de Regex...), para operadores que dependem delas.</summary>
    FluentQueryOptions Options { get; }

    /// <summary>Aplica um operador ao valor não nulo da coluna; coluna nula resulta em <c>UNKNOWN</c>, também negada.</summary>
    /// <param name="op">Operador.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="op"/> é nulo.</exception>
    Query<T> Satisfies(IValueOperator<TProp> op);

    /// <summary>Aplica um teste livre ao valor não nulo da coluna; coluna nula resulta em <c>UNKNOWN</c>, também negada.</summary>
    /// <param name="test">Teste sobre o valor (nunca recebe nulo).</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="test"/> é nulo.</exception>
    Query<T> Satisfies(Func<TProp, bool> test);
}
