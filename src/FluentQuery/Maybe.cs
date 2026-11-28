using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace FluentQuery;

/// <summary>
/// Valor lido de uma coluna, que pode estar presente, ser nulo ou estar ausente
/// (um objeto intermediário do caminho era nulo).
/// </summary>
/// <remarks>
/// <para>
/// O SQL trata as três situações como <c>NULL</c>; o FluentQuery as distingue apenas para diagnóstico.
/// Para a semântica de consulta, <see cref="IsNullOrMissing"/> é o que importa.
/// </para>
/// <para>O valor padrão (<c>default</c>) é <see cref="None"/> (ausente).</para>
/// </remarks>
/// <typeparam name="T">Tipo do valor.</typeparam>
[DebuggerDisplay("{ToString(),nq}")]
public readonly struct Maybe<T> : IEquatable<Maybe<T>>
{
    private readonly T _value;
    private readonly MaybeState _state;

    private Maybe(T value, MaybeState state)
    {
        _value = value;
        _state = state;
    }

    /// <summary>Valor ausente: o caminho até a coluna passou por um objeto nulo.</summary>
    public static Maybe<T> None => default;

    /// <summary>Valor presente e igual a <see langword="null"/>.</summary>
    public static Maybe<T> Null => new(default!, MaybeState.Null);

    /// <summary>Cria um <see cref="Maybe{T}"/> a partir de um valor; <see langword="null"/> vira <see cref="Null"/>.</summary>
    /// <param name="value">Valor lido.</param>
    /// <returns>Um <see cref="Maybe{T}"/> com valor, ou <see cref="Null"/>.</returns>
    public static Maybe<T> Some(T value) => value is null ? Null : new(value, MaybeState.Value);

    /// <summary>Indica se há um valor não nulo.</summary>
    public bool HasValue => _state == MaybeState.Value;

    /// <summary>Indica se o valor é <see langword="null"/> (o caminho foi resolvido até o fim).</summary>
    public bool IsNull => _state == MaybeState.Null;

    /// <summary>Indica se o valor está ausente (um objeto intermediário do caminho era nulo).</summary>
    public bool IsMissing => _state == MaybeState.Missing;

    /// <summary>Indica se o valor é nulo ou ausente, ou seja, <c>NULL</c> no SQL.</summary>
    public bool IsNullOrMissing => _state != MaybeState.Value;

    /// <summary>O valor não nulo.</summary>
    /// <exception cref="InvalidOperationException">Quando <see cref="HasValue"/> é <see langword="false"/>.</exception>
    public T Value => HasValue
        ? _value
        : throw new InvalidOperationException(
            "Maybe<T> sem valor: verifique HasValue (ou IsNullOrMissing) antes de ler Value, ou use GetValueOrDefault().");

    /// <summary>O valor, ou <c>default</c> quando nulo ou ausente.</summary>
    /// <returns>O valor ou <c>default(T)</c>.</returns>
    public T? GetValueOrDefault() => HasValue ? _value : default;

    /// <summary>O valor, ou <paramref name="fallback"/> quando nulo ou ausente.</summary>
    /// <param name="fallback">Valor devolvido quando não há valor.</param>
    /// <returns>O valor ou <paramref name="fallback"/>.</returns>
    public T GetValueOrDefault(T fallback) => HasValue ? _value : fallback;

    /// <summary>Devolve este valor se houver; senão, <paramref name="other"/> (base do <c>COALESCE</c>).</summary>
    /// <param name="other">Alternativa.</param>
    /// <returns>O primeiro dos dois que tiver valor (ou <paramref name="other"/>).</returns>
    public Maybe<T> Or(Maybe<T> other) => HasValue ? this : other;

    /// <summary>Projeta o valor, mantendo nulo/ausente como está (útil no lado opcional de um JOIN externo).</summary>
    /// <typeparam name="TResult">Tipo projetado.</typeparam>
    /// <param name="selector">Projeção aplicada só quando há valor.</param>
    /// <returns>O valor projetado, ou nulo/ausente.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="selector"/> é nulo.</exception>
    public Maybe<TResult> Select<TResult>(Func<T, TResult> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        return _state switch
        {
            MaybeState.Value => Maybe<TResult>.Some(selector(_value)),
            MaybeState.Null => Maybe<TResult>.Null,
            _ => Maybe<TResult>.None,
        };
    }

    /// <inheritdoc/>
    public bool Equals(Maybe<T> other)
        => _state == other._state && (_state != MaybeState.Value || EqualityComparer<T>.Default.Equals(_value, other._value));

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Maybe<T> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
        => _state == MaybeState.Value ? HashCode.Combine(_state, EqualityComparer<T>.Default.GetHashCode(_value!)) : (int)_state;

    /// <inheritdoc/>
    public override string ToString() => _state switch
    {
        MaybeState.Value => _value?.ToString() ?? string.Empty,
        MaybeState.Null => "NULL",
        _ => "NULL (ausente)",
    };

    /// <summary>Igualdade estrutural.</summary>
    /// <param name="left">Primeiro valor.</param>
    /// <param name="right">Segundo valor.</param>
    /// <returns><see langword="true"/> quando iguais.</returns>
    public static bool operator ==(Maybe<T> left, Maybe<T> right) => left.Equals(right);

    /// <summary>Desigualdade estrutural.</summary>
    /// <param name="left">Primeiro valor.</param>
    /// <param name="right">Segundo valor.</param>
    /// <returns><see langword="true"/> quando diferentes.</returns>
    public static bool operator !=(Maybe<T> left, Maybe<T> right) => !left.Equals(right);
}

internal enum MaybeState : byte
{
    Missing = 0,
    Null = 1,
    Value = 2,
}
