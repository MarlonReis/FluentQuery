using System;
using System.Numerics;
using FluentQuery.Internal.Windows;

namespace FluentQuery;

/// <summary>Funções de janela prontas, para usar com <c>Query&lt;T&gt;.WithWindow</c>.</summary>
public static class WindowFunctions
{
    /// <summary><c>ROW_NUMBER()</c>: 1, 2, 3... por partição.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <returns>A função.</returns>
    public static IWindowFunction<T, int> RowNumber<T>() => RowNumberFunction<T>.Instance;

    /// <summary><c>RANK()</c>: empates recebem o mesmo número e há saltos (1, 1, 3).</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <returns>A função.</returns>
    public static IWindowFunction<T, int> Rank<T>() => RankFunction<T>.Instance;

    /// <summary><c>DENSE_RANK()</c>: empates recebem o mesmo número, sem saltos (1, 1, 2).</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <returns>A função.</returns>
    public static IWindowFunction<T, int> DenseRank<T>() => DenseRankFunction<T>.Instance;

    /// <summary><c>LAG(valor, offset, padrão)</c>: valor da linha <paramref name="offset"/> posições antes.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <typeparam name="TValue">Tipo do valor.</typeparam>
    /// <param name="value">Valor lido da outra linha.</param>
    /// <param name="offset">Distância (≥ 0).</param>
    /// <param name="defaultValue">Valor quando a linha não existe; padrão: ausente (<c>NULL</c>).</param>
    /// <returns>A função.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="value"/> é nulo.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Quando <paramref name="offset"/> é negativo.</exception>
    public static IWindowFunction<T, Maybe<TValue>> Lag<T, TValue>(Func<T, TValue> value, int offset = 1, Maybe<TValue> defaultValue = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        return new ShiftFunction<T, TValue>(value, -offset, defaultValue);
    }

    /// <summary><c>LEAD(valor, offset, padrão)</c>: valor da linha <paramref name="offset"/> posições depois.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <typeparam name="TValue">Tipo do valor.</typeparam>
    /// <param name="value">Valor lido da outra linha.</param>
    /// <param name="offset">Distância (≥ 0).</param>
    /// <param name="defaultValue">Valor quando a linha não existe; padrão: ausente (<c>NULL</c>).</param>
    /// <returns>A função.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="value"/> é nulo.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Quando <paramref name="offset"/> é negativo.</exception>
    public static IWindowFunction<T, Maybe<TValue>> Lead<T, TValue>(Func<T, TValue> value, int offset = 1, Maybe<TValue> defaultValue = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        return new ShiftFunction<T, TValue>(value, offset, defaultValue);
    }

    /// <summary><c>SUM(valor) OVER (... ROWS UNBOUNDED PRECEDING)</c>: total acumulado linha a linha.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="value">Valor somado.</param>
    /// <returns>A função.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="value"/> é nulo.</exception>
    public static IWindowFunction<T, TNumber> RunningTotal<T, TNumber>(Func<T, TNumber> value) where TNumber : INumber<TNumber>
        => new RunningTotalFunction<T, TNumber>(value);
}
