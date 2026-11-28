namespace FluentQuery;

/// <summary>Estado de uma agregação em andamento. Não é thread-safe: pertence a uma única execução.</summary>
/// <typeparam name="TValue">Tipo dos valores agregados.</typeparam>
/// <typeparam name="TResult">Tipo do resultado.</typeparam>
public interface IAccumulator<in TValue, out TResult>
{
    /// <summary>Acrescenta um valor (nunca nulo).</summary>
    /// <param name="value">Valor.</param>
    void Add(TValue value);

    /// <summary>Resultado com os valores acrescentados até agora (de um conjunto vazio quando nada foi acrescentado).</summary>
    TResult Result { get; }
}
