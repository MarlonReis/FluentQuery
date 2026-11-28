using System;
using System.Linq.Expressions;
using System.Numerics;
using FluentQuery.Internal.Windows;

namespace FluentQuery;

// Funções de janela: OVER (PARTITION BY partitionBy ORDER BY orderBy). Devolvem as linhas na ordem original,
// acompanhadas do valor calculado. partitionBy é opcional (null = uma única partição).
public sealed partial class Query<T>
{
    /// <summary>Aplica qualquer <see cref="IWindowFunction{T, TResult}"/> (pronta em <see cref="WindowFunctions"/> ou sua).</summary>
    /// <typeparam name="TOrder">Tipo da chave de ordenação da janela.</typeparam>
    /// <typeparam name="TResult">Tipo do valor calculado.</typeparam>
    /// <param name="function">Função de janela.</param>
    /// <param name="orderBy">ORDER BY da janela.</param>
    /// <param name="partitionBy">PARTITION BY (opcional).</param>
    /// <param name="descending">Ordem decrescente.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <returns>Consulta de pares (linha, valor), na ordem original.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="function"/> ou <paramref name="orderBy"/> é nulo.</exception>
    public Query<(T Item, TResult Value)> WithWindow<TOrder, TResult>(
        IWindowFunction<T, TResult> function,
        Expression<Func<T, TOrder>> orderBy,
        Func<T, object?>? partitionBy = null,
        bool descending = false,
        NullOrdering nulls = NullOrdering.Default)
    {
        ArgumentNullException.ThrowIfNull(function);
        var order = Column(orderBy);
        return Derive(WindowEngine.Run(AsEnumerable(), function, order, partitionBy, descending, nulls), "OVER (ORDER BY " + order.Name + ")");
    }

    /// <summary>ROW_NUMBER() OVER (...).</summary>
    /// <typeparam name="TOrder">Tipo da chave de ordenação.</typeparam>
    /// <param name="orderBy">ORDER BY da janela.</param>
    /// <param name="partitionBy">PARTITION BY (opcional).</param>
    /// <param name="descending">Ordem decrescente.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <returns>Consulta de pares (linha, número).</returns>
    public Query<(T Item, int RowNumber)> WithRowNumber<TOrder>(
        Expression<Func<T, TOrder>> orderBy, Func<T, object?>? partitionBy = null, bool descending = false, NullOrdering nulls = NullOrdering.Default)
        => Rename<int>(WithWindow(WindowFunctions.RowNumber<T>(), orderBy, partitionBy, descending, nulls));

    /// <summary>RANK() OVER (...): empates recebem o mesmo número e há saltos.</summary>
    /// <typeparam name="TOrder">Tipo da chave de ordenação.</typeparam>
    /// <param name="orderBy">ORDER BY da janela.</param>
    /// <param name="partitionBy">PARTITION BY (opcional).</param>
    /// <param name="descending">Ordem decrescente.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <returns>Consulta de pares (linha, posição).</returns>
    public Query<(T Item, int Rank)> WithRank<TOrder>(
        Expression<Func<T, TOrder>> orderBy, Func<T, object?>? partitionBy = null, bool descending = false, NullOrdering nulls = NullOrdering.Default)
        => Rename<int>(WithWindow(WindowFunctions.Rank<T>(), orderBy, partitionBy, descending, nulls));

    /// <summary>DENSE_RANK() OVER (...): empates recebem o mesmo número, sem saltos.</summary>
    /// <typeparam name="TOrder">Tipo da chave de ordenação.</typeparam>
    /// <param name="orderBy">ORDER BY da janela.</param>
    /// <param name="partitionBy">PARTITION BY (opcional).</param>
    /// <param name="descending">Ordem decrescente.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <returns>Consulta de pares (linha, posição).</returns>
    public Query<(T Item, int DenseRank)> WithDenseRank<TOrder>(
        Expression<Func<T, TOrder>> orderBy, Func<T, object?>? partitionBy = null, bool descending = false, NullOrdering nulls = NullOrdering.Default)
        => Rename<int>(WithWindow(WindowFunctions.DenseRank<T>(), orderBy, partitionBy, descending, nulls));

    /// <summary>LAG(valor, offset) OVER (...): valor da linha anterior (ausente quando não existe).</summary>
    /// <typeparam name="TOrder">Tipo da chave de ordenação.</typeparam>
    /// <typeparam name="TValue">Tipo do valor.</typeparam>
    /// <param name="orderBy">ORDER BY da janela.</param>
    /// <param name="value">Valor lido da linha anterior.</param>
    /// <param name="offset">Distância.</param>
    /// <param name="partitionBy">PARTITION BY (opcional).</param>
    /// <param name="descending">Ordem decrescente.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <param name="defaultValue">Valor quando a linha anterior não existe (padrão: ausente).</param>
    /// <returns>Consulta de pares (linha, valor).</returns>
    public Query<(T Item, Maybe<TValue> Value)> WithLag<TOrder, TValue>(
        Expression<Func<T, TOrder>> orderBy, Func<T, TValue> value, int offset = 1, Func<T, object?>? partitionBy = null,
        bool descending = false, NullOrdering nulls = NullOrdering.Default, Maybe<TValue> defaultValue = default)
        => WithWindow(WindowFunctions.Lag(value, offset, defaultValue), orderBy, partitionBy, descending, nulls);

    /// <summary>LEAD(valor, offset) OVER (...): valor da linha seguinte (ausente quando não existe).</summary>
    /// <typeparam name="TOrder">Tipo da chave de ordenação.</typeparam>
    /// <typeparam name="TValue">Tipo do valor.</typeparam>
    /// <param name="orderBy">ORDER BY da janela.</param>
    /// <param name="value">Valor lido da linha seguinte.</param>
    /// <param name="offset">Distância.</param>
    /// <param name="partitionBy">PARTITION BY (opcional).</param>
    /// <param name="descending">Ordem decrescente.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <param name="defaultValue">Valor quando a linha seguinte não existe (padrão: ausente).</param>
    /// <returns>Consulta de pares (linha, valor).</returns>
    public Query<(T Item, Maybe<TValue> Value)> WithLead<TOrder, TValue>(
        Expression<Func<T, TOrder>> orderBy, Func<T, TValue> value, int offset = 1, Func<T, object?>? partitionBy = null,
        bool descending = false, NullOrdering nulls = NullOrdering.Default, Maybe<TValue> defaultValue = default)
        => WithWindow(WindowFunctions.Lead(value, offset, defaultValue), orderBy, partitionBy, descending, nulls);

    /// <summary>SUM(valor) OVER (PARTITION BY ... ORDER BY ... ROWS UNBOUNDED PRECEDING).</summary>
    /// <typeparam name="TOrder">Tipo da chave de ordenação.</typeparam>
    /// <typeparam name="TNumber">Tipo numérico.</typeparam>
    /// <param name="orderBy">ORDER BY da janela.</param>
    /// <param name="value">Valor somado.</param>
    /// <param name="partitionBy">PARTITION BY (opcional).</param>
    /// <param name="descending">Ordem decrescente.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <returns>Consulta de pares (linha, total acumulado).</returns>
    public Query<(T Item, TNumber Total)> WithRunningTotal<TOrder, TNumber>(
        Expression<Func<T, TOrder>> orderBy, Func<T, TNumber> value, Func<T, object?>? partitionBy = null,
        bool descending = false, NullOrdering nulls = NullOrdering.Default)
        where TNumber : INumber<TNumber>
        => Rename<TNumber>(WithWindow(WindowFunctions.RunningTotal<T, TNumber>(value), orderBy, partitionBy, descending, nulls));

    // Os nomes dos elementos de tupla são só do compilador: a conversão é uma identidade.
    private static Query<(T Item, TValue)> Rename<TValue>(Query<(T Item, TValue Value)> query) => query;
}
