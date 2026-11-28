using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace FluentQuery.ParityTests;

/// <summary>Linha da tabela de paridade: todas as colunas, menos o Id, aceitam NULL.</summary>
public sealed record Row(int Id, int? A, int? B, string? S);

/// <summary>Banco SQLite em memória com a mesma tabela que os testes consultam pelo FluentQuery.</summary>
[SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Os textos SQL são constantes dos próprios testes; não há entrada de usuário.")]
public sealed class SqliteDatabase : IDisposable
{
    public static readonly IReadOnlyList<Row> Rows =
    [
        new(1, 1, 1, "x"),
        new(2, 1, null, null),
        new(3, null, 2, "y"),
        new(4, null, null, "x"),
        new(5, 3, 2, "X"),
        new(6, 2, 3, ""),
        new(7, 2, 2, "xy"),
    ];

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public SqliteDatabase()
    {
        _connection.Open();

        // LIKE do SQLite ignora caixa por padrão; o LIKE do FluentQuery é ordinal (como o COLLATE binário).
        Execute("PRAGMA case_sensitive_like = ON;");
        Execute("CREATE TABLE t (Id INTEGER PRIMARY KEY, A INTEGER NULL, B INTEGER NULL, S TEXT NULL);");

        foreach (var row in Rows)
        {
            using var insert = _connection.CreateCommand();
            insert.CommandText = "INSERT INTO t (Id, A, B, S) VALUES ($id, $a, $b, $s);";
            insert.Parameters.AddWithValue("$id", row.Id);
            insert.Parameters.AddWithValue("$a", row.A is { } a ? a : DBNull.Value);
            insert.Parameters.AddWithValue("$b", row.B is { } b ? b : DBNull.Value);
            insert.Parameters.AddWithValue("$s", (object?)row.S ?? DBNull.Value);
            insert.ExecuteNonQuery();
        }
    }

    public static Query<Row> Query => Rows.AsQuery();

    /// <summary>Executa uma consulta que devolve uma coluna de inteiros (Ids) na ordem do banco.</summary>
    public int[] Ids(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var ids = new List<int>();
        while (reader.Read())
        {
            ids.Add(reader.GetInt32(0));
        }

        return [.. ids];
    }

    /// <summary>Executa uma consulta escalar; <c>NULL</c> vira <see langword="null"/>.</summary>
    public double? Scalar(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : Convert.ToDouble(value, CultureInfo.InvariantCulture);
    }

    public void Dispose() => _connection.Dispose();

    private void Execute(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
