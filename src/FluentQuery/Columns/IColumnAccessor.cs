namespace FluentQuery;

/// <summary>Lê o valor de uma coluna de uma linha, sem lançar exceção quando o caminho passa por nulos.</summary>
/// <remarks>
/// Implemente para criar colunas calculadas reutilizáveis e passe a instância para
/// <see cref="Query{T}.Where{TProp}(IColumnAccessor{T, TProp})"/>.
/// Pós-condição: <see cref="Get(T)"/> nunca lança por causa de nulos e não tem efeitos colaterais.
/// </remarks>
/// <typeparam name="T">Tipo da linha.</typeparam>
/// <typeparam name="TProp">Tipo da coluna.</typeparam>
public interface IColumnAccessor<in T, TProp>
{
    /// <summary>Nome da coluna, usado em <c>ToString()</c> e em mensagens (por exemplo, <c>Departamento.Nome</c>).</summary>
    string Name { get; }

    /// <summary>Valor da coluna na linha.</summary>
    /// <param name="row">Linha (pode ser nula: o resultado é ausente).</param>
    /// <returns>O valor, <see cref="Maybe{T}.Null"/> ou <see cref="Maybe{T}.None"/>.</returns>
    Maybe<TProp> Get(T row);
}
