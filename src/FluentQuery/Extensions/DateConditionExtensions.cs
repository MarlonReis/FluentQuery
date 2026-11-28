using System;
using FluentQuery.Internal.Operators;

namespace FluentQuery;

/// <summary>Operadores para colunas de data (<see cref="DateTime"/>).</summary>
public static class DateConditionExtensions
{
    /// <summary><c>EXTRACT(YEAR FROM coluna) = ano</c>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de data.</param>
    /// <param name="year">Ano.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public static Query<T> InYear<T>(this ICondition<T, DateTime> condition, int year)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Satisfies(new DelegateOperator<DateTime>(d => d.Year == year, $"IN YEAR {year}"));
    }

    /// <summary>Data dentro do mês informado.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de data.</param>
    /// <param name="year">Ano.</param>
    /// <param name="month">Mês (1 a 12).</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public static Query<T> InMonth<T>(this ICondition<T, DateTime> condition, int year, int month)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Satisfies(new DelegateOperator<DateTime>(d => d.Year == year && d.Month == month, $"IN MONTH {year}-{month:00}"));
    }

    /// <summary><c>CAST(coluna AS DATE) = data</c> (ignora a hora).</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de data.</param>
    /// <param name="date">Data comparada.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public static Query<T> OnDate<T>(this ICondition<T, DateTime> condition, DateTime date)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return condition.Satisfies(new DelegateOperator<DateTime>(d => d.Date == date.Date, $"ON DATE {date:yyyy-MM-dd}"));
    }

    /// <summary>Data anterior ao "agora" do <see cref="FluentQueryOptions.TimeProvider"/>, lido a cada execução.</summary>
    /// <remarks>Compara pelo instante UTC; datas com <see cref="DateTimeKind.Unspecified"/> são tratadas como locais.</remarks>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de data.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public static Query<T> InThePast<T>(this ICondition<T, DateTime> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        var clock = condition.Options.TimeProvider;
        return condition.Satisfies(new DelegateOperator<DateTime>(d => ToUtc(d) < clock.GetUtcNow().UtcDateTime, "< CURRENT_TIMESTAMP"));
    }

    /// <summary>Data posterior ao "agora" do <see cref="FluentQueryOptions.TimeProvider"/>, lido a cada execução.</summary>
    /// <remarks>Compara pelo instante UTC; datas com <see cref="DateTimeKind.Unspecified"/> são tratadas como locais.</remarks>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de data.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public static Query<T> InTheFuture<T>(this ICondition<T, DateTime> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        var clock = condition.Options.TimeProvider;
        return condition.Satisfies(new DelegateOperator<DateTime>(d => ToUtc(d) > clock.GetUtcNow().UtcDateTime, "> CURRENT_TIMESTAMP"));
    }

    private static DateTime ToUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
}
