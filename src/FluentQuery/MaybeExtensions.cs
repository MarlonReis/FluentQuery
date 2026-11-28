namespace FluentQuery;

/// <summary>Conversões de <see cref="Maybe{T}"/> para os tipos anuláveis do C#.</summary>
public static class MaybeExtensions
{
    /// <summary>Converte para <c>T?</c> (<see cref="System.Nullable{T}"/>): nulo ou ausente viram <see langword="null"/>.</summary>
    /// <typeparam name="T">Tipo de valor.</typeparam>
    /// <param name="maybe">Valor.</param>
    /// <returns>O valor ou <see langword="null"/>.</returns>
    public static T? ToNullable<T>(this Maybe<T> maybe) where T : struct => maybe.HasValue ? maybe.Value : null;

    /// <summary>Converte para referência anulável: nulo ou ausente viram <see langword="null"/>.</summary>
    /// <typeparam name="T">Tipo de referência.</typeparam>
    /// <param name="maybe">Valor.</param>
    /// <returns>O valor ou <see langword="null"/>.</returns>
    public static T? OrNull<T>(this Maybe<T> maybe) where T : class? => maybe.HasValue ? maybe.Value : null;
}
