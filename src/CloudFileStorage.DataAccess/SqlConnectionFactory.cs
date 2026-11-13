using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace CloudFileStorage.DataAccess;

/// <summary>
/// Creates SqlConnection instances from the configured connection string.
/// Centralizing this keeps connection-string handling in one place and
/// makes the repositories easy to unit test against a fake factory.
/// </summary>
public interface ISqlConnectionFactory
{
    SqlConnection CreateConnection();
}

public class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SqlServer")
            ?? throw new InvalidOperationException("Missing 'ConnectionStrings:SqlServer' configuration value.");
    }

    public SqlConnection CreateConnection() => new SqlConnection(_connectionString);
}
