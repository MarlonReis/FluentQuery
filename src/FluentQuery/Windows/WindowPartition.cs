using System;
using System.Collections.Generic;
using System.Threading;
using FluentQuery.Internal.Windows;

namespace FluentQuery;

/// <summary>
/// Uma partição de uma função de janela (<c>OVER (PARTITION BY ... ORDER BY ...)</c>), já ordenada.
/// </summary>
/// <typeparam name="T">Tipo das linhas.</typeparam>
public sealed class WindowPartition<T>
{
    private readonly Func<int, int, bool> _isPeer;
    private readonly Lazy<FrameResolver> _frames;

    internal WindowPartition(IReadOnlyList<T> rows, Func<int, int, bool> isPeer, Func<int, double?>? rangeKey = null)
    {
        Rows = rows;
        _isPeer = isPeer;

        // O resolvedor de frames (grupos de pares) só é montado se alguma função usar frames.
        _frames = new Lazy<FrameResolver>(() => new FrameResolver(rows.Count, isPeer, rangeKey), LazyThreadSafetyMode.ExecutionAndPublication);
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

    /// <summary>
    /// Posições (em <see cref="Rows"/>) que estão no frame da linha <paramref name="position"/>, em ordem.
    /// Use em funções de janela próprias que respeitam frames.
    /// </summary>
    /// <param name="position">Linha atual.</param>
    /// <param name="frame">Frame.</param>
    /// <returns>As posições do frame (pode ser vazio).</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="frame"/> é nulo.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Quando <paramref name="position"/> está fora da partição.</exception>
    /// <exception cref="InvalidOperationException">Para RANGE com deslocamento sobre um ORDER BY não numérico.</exception>
    public IReadOnlyList<int> FrameIndexes(int position, WindowFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentOutOfRangeException.ThrowIfNegative(position);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(position, Count);
        return _frames.Value.Resolve(position, frame);
    }
}
