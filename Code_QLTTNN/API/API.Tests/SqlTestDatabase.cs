using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Data.SqlClient;

namespace API.Tests;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("QLTTNN_TEST_SQL_CONNECTION")))
            Skip = "Cần QLTTNN_TEST_SQL_CONNECTION trỏ đến SQL Server dành cho kiểm thử.";
    }
}

public sealed class SqlTestDatabase : IAsyncLifetime
{
    private readonly string databaseName = "QLTTNN_AuthTests_" + Guid.NewGuid().ToString("N");
    private string? masterConnection;
    private bool connected;
    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable("QLTTNN_TEST_SQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(configured)) return;
        var settings = new SqlConnectionStringBuilder(configured) { InitialCatalog = "master" };
        masterConnection = settings.ConnectionString;
        settings.InitialCatalog = databaseName;
        ConnectionString = settings.ConnectionString;
        await using var connection = new SqlConnection(masterConnection);
        await connection.OpenAsync();
        connected = true;
        await ApplyScriptAsync(connection, "SQLBTL27.sql");
        await ApplyScriptAsync(connection, "20261223_Authentication.sql");
        // Bản cập nhật cấu trúc phải chạy lại an toàn trên cơ sở dữ liệu đã nâng cấp.
        await ApplyScriptAsync(connection, "20261223_Authentication.sql");
    }

    private async Task ApplyScriptAsync(SqlConnection connection, string fileName)
    {
        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Schema", fileName));
        sql = sql.Replace("QLTrungTamNgoaiNgu", databaseName, StringComparison.Ordinal);
        foreach (var batch in Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(batch)) await connection.ExecuteAsync(batch);
    }

    public async Task DisposeAsync()
    {
        if (masterConnection is null || !connected) return;
        if (!Regex.IsMatch(databaseName, @"^QLTTNN_AuthTests_[0-9a-f]{32}$"))
            throw new InvalidOperationException("Tên cơ sở dữ liệu kiểm thử không hợp lệ.");
        SqlConnection.ClearAllPools();
        await using var connection = new SqlConnection(masterConnection);
        await connection.ExecuteAsync($"IF DB_ID(N'{databaseName}') IS NOT NULL BEGIN ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}]; END;");
    }
}
