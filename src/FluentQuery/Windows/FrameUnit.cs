namespace FluentQuery;

/// <summary>Unidade do frame de uma janela.</summary>
public enum FrameUnit
{
    /// <summary><c>ROWS</c>: deslocamentos contam linhas físicas.</summary>
    Rows,

    /// <summary><c>RANGE</c>: deslocamentos são distâncias no valor do <c>ORDER BY</c>; linhas empatadas entram juntas.</summary>
    Range,

    /// <summary><c>GROUPS</c>: deslocamentos contam grupos de linhas empatadas (pares).</summary>
    Groups,
}
