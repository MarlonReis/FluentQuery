using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FluentQuery;

/// <summary>Registro do FluentQuery em um <see cref="IServiceCollection"/>.</summary>
public static class FluentQueryServiceCollectionExtensions
{
    /// <summary>
    /// Registra <see cref="FluentQueryOptions"/>, <see cref="IExpressionCompiler"/> e <see cref="IQueryFactory"/> como singletons.
    /// Registros já existentes não são substituídos (<c>TryAdd</c>).
    /// </summary>
    /// <param name="services">Coleção de serviços.</param>
    /// <param name="options">Opções; padrão: <see cref="FluentQueryOptions.Default"/>.</param>
    /// <returns>A própria coleção, para encadear.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="services"/> é nulo.</exception>
    /// <example>
    /// <code>
    /// services.AddFluentQuery(new FluentQueryOptions { RegexTimeout = TimeSpan.FromMilliseconds(250) });
    ///
    /// public sealed class Relatorio(IQueryFactory queries)
    /// {
    ///     public int Ativos(IEnumerable&lt;Cliente&gt; clientes) =&gt; queries.From(clientes).Where(c =&gt; c.Ativo).IsTrue().Count();
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddFluentQuery(this IServiceCollection services, FluentQueryOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddFluentQuery(_ => options ?? FluentQueryOptions.Default);
    }

    /// <summary>Registra o FluentQuery com opções criadas a partir do contêiner (por exemplo, com um <see cref="TimeProvider"/> registrado).</summary>
    /// <param name="services">Coleção de serviços.</param>
    /// <param name="optionsFactory">Cria as opções (chamado uma vez).</param>
    /// <returns>A própria coleção, para encadear.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    public static IServiceCollection AddFluentQuery(this IServiceCollection services, Func<IServiceProvider, FluentQueryOptions> optionsFactory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(optionsFactory);

        services.TryAddSingleton(optionsFactory);
        services.TryAddSingleton(sp => sp.GetRequiredService<FluentQueryOptions>().ExpressionCompiler);
        services.TryAddSingleton<IQueryFactory>(sp => new QueryFactory(sp.GetRequiredService<FluentQueryOptions>()));
        return services;
    }
}
