using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Operators;

/// <summary>Tipos de comparação de ordem.</summary>
internal enum ComparisonKind
{
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
}
