using System;

namespace FluentQuery;

/// <summary>Operadores de texto para <see cref="ICondition{T, TProp}"/> (LIKE, ILIKE, prefixo, sufixo, contém).</summary>
public static class StringConditionExtensions
{
    /// <summary><c>coluna LIKE padrão [ESCAPE c]</c>: <c>%</c> casa qualquer sequência, <c>_</c> casa um caractere. Diferencia maiúsculas.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de texto.</param>
    /// <param name="pattern">Padrão LIKE.</param>
    /// <param name="escape">Caractere de escape opcional (por exemplo, <c>'\\'</c> para buscar <c>%</c> literal).</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> ou <paramref name="pattern"/> é nulo.</exception>
    public static Query<T> Like<T>(this ICondition<T, string?> condition, string pattern, char? escape = null)
        => LikeCore(condition, pattern, escape, ignoreCase: false);

    /// <summary><c>coluna ILIKE padrão</c>: como <see cref="Like{T}"/>, sem diferenciar maiúsculas (PostgreSQL).</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de texto.</param>
    /// <param name="pattern">Padrão LIKE.</param>
    /// <param name="escape">Caractere de escape opcional.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> ou <paramref name="pattern"/> é nulo.</exception>
    public static Query<T> ILike<T>(this ICondition<T, string?> condition, string pattern, char? escape = null)
        => LikeCore(condition, pattern, escape, ignoreCase: true);

    /// <summary><c>coluna LIKE 'prefixo%'</c>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de texto.</param>
    /// <param name="prefix">Prefixo.</param>
    /// <param name="comparison">Comparação de texto (padrão: ordinal).</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> ou <paramref name="prefix"/> é nulo.</exception>
    public static Query<T> StartsWith<T>(this ICondition<T, string?> condition, string prefix, StringComparison comparison = StringComparison.Ordinal)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(prefix);
        return condition.Satisfies(v => v!.StartsWith(prefix, comparison));
    }

    /// <summary><c>coluna LIKE '%sufixo'</c>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de texto.</param>
    /// <param name="suffix">Sufixo.</param>
    /// <param name="comparison">Comparação de texto (padrão: ordinal).</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> ou <paramref name="suffix"/> é nulo.</exception>
    public static Query<T> EndsWith<T>(this ICondition<T, string?> condition, string suffix, StringComparison comparison = StringComparison.Ordinal)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(suffix);
        return condition.Satisfies(v => v!.EndsWith(suffix, comparison));
    }

    /// <summary><c>coluna LIKE '%trecho%'</c>.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de texto.</param>
    /// <param name="value">Trecho procurado.</param>
    /// <param name="comparison">Comparação de texto (padrão: ordinal).</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> ou <paramref name="value"/> é nulo.</exception>
    public static Query<T> Contains<T>(this ICondition<T, string?> condition, string value, StringComparison comparison = StringComparison.Ordinal)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(value);
        return condition.Satisfies(v => v!.Contains(value, comparison));
    }

    /// <summary>Igualdade de texto sem diferenciar maiúsculas (ordinal).</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="condition">Condição sobre uma coluna de texto.</param>
    /// <param name="value">Valor comparado.</param>
    /// <returns>A consulta com a condição.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> ou <paramref name="value"/> é nulo.</exception>
    public static Query<T> EqualToIgnoreCase<T>(this ICondition<T, string?> condition, string value)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(value);
        return condition.Satisfies(v => string.Equals(v, value, StringComparison.OrdinalIgnoreCase));
    }

    private static Query<T> LikeCore<T>(ICondition<T, string?> condition, string pattern, char? escape, bool ignoreCase)
    {
        ArgumentNullException.ThrowIfNull(condition);
        var matcher = LikePattern.Parse(pattern, escape, ignoreCase);
        return condition.Satisfies(v => matcher.IsMatch(v!));
    }
}
