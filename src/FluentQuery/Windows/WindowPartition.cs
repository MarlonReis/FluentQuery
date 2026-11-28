using System;
using System.Collections.Generic;

namespace FluentQuery;

/// <summary>
/// Uma partição de uma função de janela (<c>OVER (PARTITION BY ... ORDER BY ...)</c>), já ordenada.
/// </summary>
/// <typeparam name="T">Tipo das linhas.</typeparam>
public sealed class WindowPartition<T>
{
    private readonly Func<int, int, bool> _isPeer;

    internal WindowPartition(IReadOnlyList<T> rows, Func<int, int, bool> isPeer)
    {
        Rows = rows;
        _isPeer = isPeer;
    }

    /// <summary>Linhas da partição na ordem do <c>ORDER BY</c> da janela.</summary>
    public IReadOnlyList<T> Rows { get; }

    /// <summary>Quantidade de linhas.</summary>
    public int Count => Rows.Count;

    /// <summary>Indica se as linhas nas posições <paramref name="a"/> e <paramref name="b"/> empatam no <c>ORDER BY</c> (são "pares", <i>peers</i>).</summary>
    /// <param name="a">Posição na partição.</param>
    /// <param name="b">Posição na partição.</param>
    /// <returns><see langword="true"/> quando empatam.</returns>
    public bool IsPeer(int a, int b) => _isPeer(a, b);
}
