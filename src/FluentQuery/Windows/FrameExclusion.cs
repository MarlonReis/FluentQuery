namespace FluentQuery;

/// <summary>Cláusula <c>EXCLUDE</c> do frame.</summary>
public enum FrameExclusion
{
    /// <summary><c>EXCLUDE NO OTHERS</c> (padrão): não exclui nada.</summary>
    NoOthers,

    /// <summary><c>EXCLUDE CURRENT ROW</c>: tira a linha atual.</summary>
    CurrentRow,

    /// <summary><c>EXCLUDE GROUP</c>: tira a linha atual e as empatadas com ela.</summary>
    Group,

    /// <summary><c>EXCLUDE TIES</c>: tira as empatadas com a linha atual, mas mantém a própria linha.</summary>
    Ties,
}
