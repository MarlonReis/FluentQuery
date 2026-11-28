namespace FluentQuery;

/// <summary>
/// Função de agregação (SUM, AVG, MIN, STRING_AGG...). Ponto de extensão para agregações definidas pelo
/// usuário sem alterar o FluentQuery (princípio aberto/fechado).
/// </summary>
/// <remarks>
/// Contrato: <see cref="CreateAccumulator"/> devolve um acumulador <b>novo</b> a cada chamada; o agregador em si
/// deve ser imutável e seguro para uso concorrente. Valores nulos são descartados antes de chegar ao acumulador,
/// como no SQL.
/// </remarks>
/// <typeparam name="TValue">Tipo dos valores agregados.</typeparam>
/// <typeparam name="TResult">Tipo do resultado.</typeparam>
public interface IAggregator<in TValue, out TResult>
{
    /// <summary>Cria um acumulador vazio.</summary>
    /// <returns>Acumulador novo, de uso exclusivo de quem chamou.</returns>
    IAccumulator<TValue, TResult> CreateAccumulator();
}
