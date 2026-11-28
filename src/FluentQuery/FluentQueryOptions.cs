using System;

namespace FluentQuery;

/// <summary>
/// Configuração imutável do FluentQuery (raiz de composição). Toda consulta carrega as opções com que foi
/// criada, e as consultas derivadas (projeções, junções...) herdam as mesmas opções.
/// </summary>
/// <example>
/// <code>
/// var opcoes = new FluentQueryOptions { TimeProvider = new RelogioFixo(), RegexTimeout = TimeSpan.FromMilliseconds(200) };
/// var q = Query.From(funcionarios, opcoes).Where(f =&gt; f.Admissao).InThePast();
/// </code>
/// </example>
public sealed class FluentQueryOptions
{
    private readonly TimeSpan _regexTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Opções padrão: compilador com cache compartilhado, relógio do sistema e timeout de Regex de 1 segundo.</summary>
    public static FluentQueryOptions Default { get; } = new();

    /// <summary>Compilador de seletores de coluna. Padrão: <see cref="CachingExpressionCompiler.Shared"/>.</summary>
    public IExpressionCompiler ExpressionCompiler { get; init; } = CachingExpressionCompiler.Shared;

    /// <summary>Relógio usado por operadores relativos ao "agora" (<c>InThePast</c>, <c>InTheFuture</c>). Padrão: <see cref="TimeProvider.System"/>.</summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>Tempo máximo de cada avaliação de expressão regular (proteção contra ReDoS). Padrão: 1 segundo.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Quando o valor não é positivo.</exception>
    public TimeSpan RegexTimeout
    {
        get => _regexTimeout;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
            _regexTimeout = value;
        }
    }
}
