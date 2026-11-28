using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace FluentQuery.Internal;

/// <summary>
/// Compila seletores de coluna (<c>e =&gt; e.A.B.C</c>) em funções null-safe que devolvem
/// <see cref="Maybe{T}"/>: se qualquer objeto intermediário for nulo, o resultado é ausente
/// em vez de <see cref="NullReferenceException"/>.
/// </summary>
/// <remarks>
/// <para>
/// Algoritmo: a árvore é reescrita em um bloco que guarda cada objeto intermediário em uma
/// variável, testa se é nulo e, se for, retorna <see cref="Maybe{T}.None"/> imediatamente.
/// <c>e.A.B.C</c> vira, em pseudocódigo:
/// <c>t0 = e; if (t0 == null) return None; t1 = t0.A; if (t1 == null) return None; t2 = t1.B; if (t2 == null) return None; return Some(t2.C);</c>
/// </para>
/// <para>
/// Métodos de extensão chamados sobre um valor nulo (<c>e.Itens.Any()</c> com <c>Itens</c> nulo) também
/// resultam em ausente.
/// </para>
/// <para>
/// Lambdas aninhadas (<c>e.Itens.Any(i =&gt; ...)</c>), o lado direito de <c>&amp;&amp;</c>, <c>||</c>, <c>??</c>
/// e os ramos de <c>?:</c> não são reescritos, para preservar a avaliação em curto-circuito.
/// </para>
/// </remarks>
internal static class MemberPath
{
    private static readonly MethodInfo SomeMethodDefinition =
        typeof(MemberPath).GetMethod(nameof(Wrap), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static Func<T, Maybe<TProp>> Compile<T, TProp>(Expression<Func<T, TProp>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);

        var returnTarget = Expression.Label(typeof(Maybe<TProp>), "result");
        var rewriter = new NullSafeRewriter(returnTarget);
        var body = rewriter.Visit(selector.Body);

        var statements = new List<Expression>(rewriter.Statements)
        {
            Expression.Label(returnTarget, Expression.Call(SomeMethodDefinition.MakeGenericMethod(typeof(TProp)), body)),
        };

        var block = Expression.Block(typeof(Maybe<TProp>), rewriter.Variables, statements);
        return Expression.Lambda<Func<T, Maybe<TProp>>>(block, selector.Parameters).Compile();
    }

    private static Maybe<TValue> Wrap<TValue>(TValue value) => Maybe<TValue>.Some(value);

    private static bool CanBeNull(Type type) => !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;

    private sealed class NullSafeRewriter(LabelTarget returnTarget) : ExpressionVisitor
    {
        public List<ParameterExpression> Variables { get; } = [];

        public List<Expression> Statements { get; } = [];

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Expression is null)
            {
                return node;
            }

            var target = Visit(node.Expression);

            // Nullable<T>.HasValue nunca falha: não exige checagem de nulo.
            var isHasValue = Nullable.GetUnderlyingType(target.Type) is not null
                && node.Member.Name == nameof(Nullable<int>.HasValue);

            return node.Update(isHasValue ? target : Checked(target));
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Object is null)
            {
                // Método de extensão (e.Itens.Any()): o "this" nulo também torna o valor ausente,
                // como se fosse um método de instância. Métodos estáticos comuns não são afetados.
                if (node.Method.IsDefined(typeof(ExtensionAttribute), inherit: false) && node.Arguments.Count > 0)
                {
                    var arguments = new Expression[node.Arguments.Count];
                    arguments[0] = Checked(Visit(node.Arguments[0]));
                    for (var i = 1; i < arguments.Length; i++)
                    {
                        arguments[i] = Visit(node.Arguments[i]);
                    }

                    return node.Update(null, arguments);
                }

                return node.Update(null, Visit(node.Arguments));
            }

            var target = Visit(node.Object);
            var isSafeOnNullable = Nullable.GetUnderlyingType(target.Type) is not null
                && node.Method.Name is nameof(Nullable<int>.GetValueOrDefault) or nameof(Nullable<int>.HasValue);

            return node.Update(isSafeOnNullable ? target : Checked(target), Visit(node.Arguments));
        }

        protected override Expression VisitLambda<TDelegate>(Expression<TDelegate> node) => node;

        protected override Expression VisitBinary(BinaryExpression node)
        {
            if (node.NodeType is ExpressionType.AndAlso or ExpressionType.OrElse or ExpressionType.Coalesce)
            {
                return node.Update(Visit(node.Left), node.Conversion, node.Right);
            }

            return base.VisitBinary(node);
        }

        protected override Expression VisitConditional(ConditionalExpression node)
            => node.Update(Visit(node.Test), node.IfTrue, node.IfFalse);

        private ParameterExpression Checked(Expression value)
        {
            var variable = Expression.Variable(value.Type);
            Variables.Add(variable);
            Statements.Add(Expression.Assign(variable, value));

            if (CanBeNull(value.Type))
            {
                Statements.Add(Expression.IfThen(
                    Expression.Equal(variable, Expression.Constant(null, value.Type)),
                    Expression.Return(returnTarget, Expression.Default(returnTarget.Type))));
            }

            return variable;
        }
    }
}
