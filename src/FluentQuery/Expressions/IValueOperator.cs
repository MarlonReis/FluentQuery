namespace FluentQuery;

/// <summary>
/// Operador de comparação aplicado ao valor (não nulo) de uma coluna: o ponto de extensão para novos
/// operadores sem alterar o FluentQuery (princípio aberto/fechado).
/// </summary>
/// <remarks>
/// Use com <see cref="ICondition{T, TProp}.Satisfies(IValueOperator{TProp})"/>. O FluentQuery garante que
/// <see cref="Test(TProp)"/> nunca recebe nulo: linhas com a coluna nula são excluídas antes, como no SQL.
/// </remarks>
/// <typeparam name="TProp">Tipo do valor testado.</typeparam>
public interface IValueOperator<in TProp>
{
    /// <summary>Testa o valor. Deve ser puro (sem efeitos colaterais) e seguro para uso concorrente.</summary>
    /// <param name="value">Valor não nulo da coluna.</param>
    /// <returns><see langword="true"/> quando o valor satisfaz o operador.</returns>
    bool Test(TProp value);

    /// <summary>Descrição em sintaxe SQL, sem a coluna (por exemplo, <c>BETWEEN 1 AND 5</c>).</summary>
    /// <returns>Texto usado por <c>ToString()</c> da consulta.</returns>
    string Describe();
}
