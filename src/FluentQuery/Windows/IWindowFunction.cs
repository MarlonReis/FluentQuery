using System.Collections.Generic;

namespace FluentQuery;

/// <summary>
/// Função de janela (<c>ROW_NUMBER</c>, <c>RANK</c>, <c>LAG</c>...): calcula um valor por linha de uma partição.
/// Ponto de extensão para novas funções sem alterar o FluentQuery (princípio aberto/fechado).
/// </summary>
/// <remarks>Contrato: devolve exatamente <see cref="WindowPartition{T}.Count"/> valores, na ordem da partição; deve ser pura.</remarks>
/// <typeparam name="T">Tipo das linhas.</typeparam>
/// <typeparam name="TResult">Tipo do valor calculado.</typeparam>
public interface IWindowFunction<T, out TResult>
{
    /// <summary>Calcula os valores de uma partição.</summary>
    /// <param name="partition">Partição já ordenada.</param>
    /// <returns>Um valor por linha, na ordem de <see cref="WindowPartition{T}.Rows"/>.</returns>
    IReadOnlyList<TResult> Compute(WindowPartition<T> partition);
}
