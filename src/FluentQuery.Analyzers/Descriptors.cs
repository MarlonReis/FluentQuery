using Microsoft.CodeAnalysis;

namespace FluentQuery.Analyzers;

/// <summary>Descritores dos diagnósticos (mensagens em pt-BR).</summary>
internal static class Descriptors
{
    private const string Category = "FluentQuery";

    public static readonly DiagnosticDescriptor BooleanLambdaInWhere = new(
        DiagnosticIds.BooleanLambdaInWhere,
        "Expressão booleana passada como coluna",
        "'{0}' recebe uma coluna, não um predicado: use 'Filter(...)' ou complete com '.IsTrue()'",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "No FluentQuery, Where(e => e.Coluna) inicia uma condição sobre a coluna. Uma expressão booleana como e => e.Idade > 18 vira uma coluna bool que ainda precisa de um operador.");

    public static readonly DiagnosticDescriptor ComparisonWithNull = new(
        DiagnosticIds.ComparisonWithNull,
        "Comparação com NULL é sempre UNKNOWN",
        "'{0}(null)' nunca seleciona linhas (no SQL, '= NULL' é UNKNOWN): use '{1}()'",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Como no SQL, comparar com NULL resulta em UNKNOWN, e o WHERE descarta a linha. Use IsNull() ou IsNotNull().");

    public static readonly DiagnosticDescriptor DiscardedResult = new(
        DiagnosticIds.DiscardedResult,
        "Resultado do FluentQuery descartado",
        "O resultado de '{0}' é descartado: consultas e comandos DML do FluentQuery devolvem um novo valor e não alteram a origem",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Os métodos do FluentQuery são puros. Atribua o resultado; para alterar a própria lista, use o pacote FluentQuery.InPlace.");
}
