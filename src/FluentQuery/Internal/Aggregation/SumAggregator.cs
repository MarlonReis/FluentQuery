using System;
using System.Collections.Generic;
using System.Numerics;

namespace FluentQuery.Internal.Aggregation;

internal sealed class SumAggregator<TNumber> : IAggregator<TNumber, TNumber>
    where TNumber : INumber<TNumber>
{
    public static SumAggregator<TNumber> Instance { get; } = new();

    public IAccumulator<TNumber, TNumber> CreateAccumulator() => new Accumulator();

    private sealed class Accumulator : IAccumulator<TNumber, TNumber>
    {
        public TNumber Result { get; private set; } = TNumber.Zero;

        // checked: estouro lança OverflowException (como o SQL), em vez de dar a volta em silêncio.
        public void Add(TNumber value) => Result = checked(Result + value);
    }
}
