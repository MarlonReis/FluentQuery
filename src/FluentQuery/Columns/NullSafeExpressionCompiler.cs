using System;
using System.Linq.Expressions;

using FluentQuery.Internal;

namespace FluentQuery;

/// <summary>Compilador sem cache: reescreve a árvore de forma null-safe e compila a cada chamada.</summary>
/// <remarks>Útil como base para decoradores (como <see cref="CachingExpressionCompiler"/>) e em testes.</remarks>
public sealed class NullSafeExpressionCompiler : IExpressionCompiler
{
    /// <summary>Instância compartilhada (o tipo não tem estado).</summary>
    public static NullSafeExpressionCompiler Instance { get; } = new();

    /// <inheritdoc/>
    public Func<T, Maybe<TProp>> CompileColumn<T, TProp>(Expression<Func<T, TProp>> column) => MemberPath.Compile(column);
}
