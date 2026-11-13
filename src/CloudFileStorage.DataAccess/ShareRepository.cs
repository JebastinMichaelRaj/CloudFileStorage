using System.Data;
using CloudFileStorage.Core.Interfaces;
using CloudFileStorage.Core.Models;
using Microsoft.Data.SqlClient;

namespace CloudFileStorage.DataAccess;

public class ShareRepository : IShareRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public ShareRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<FileShare?> CreateShareAsync(Guid fileId, int sharedWithUserId, int sharedByUserId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_CreateShare", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@FileId", fileId);
        command.Parameters.AddWithValue("@SharedWithUserId", sharedWithUserId);
        command.Parameters.AddWithValue("@SharedByUserId", sharedByUserId);

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new FileShare
            {
                ShareId = reader.GetInt32(reader.GetOrdinal("ShareId")),
                FileId = reader.GetGuid(reader.GetOrdinal("FileId")),
                SharedWithUserId = reader.GetInt32(reader.GetOrdinal("SharedWithUserId")),
                SharedAtUtc = reader.GetDateTime(reader.GetOrdinal("SharedAtUtc"))
            };
        }
        return null;
    }

    public async Task<bool> RevokeShareAsync(Guid fileId, int sharedWithUserId, int requestingUserId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_RevokeShare", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@FileId", fileId);
        command.Parameters.AddWithValue("@SharedWithUserId", sharedWithUserId);
        command.Parameters.AddWithValue("@RequestingUserId", requestingUserId);

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    public async Task<IReadOnlyList<FileShare>> GetSharesForFileAsync(Guid fileId)
    {
        var results = new List<FileShare>();
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_GetSharesForFile", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@FileId", fileId);

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new FileShare
            {
                ShareId = reader.GetInt32(reader.GetOrdinal("ShareId")),
                FileId = reader.GetGuid(reader.GetOrdinal("FileId")),
                SharedWithUserId = reader.GetInt32(reader.GetOrdinal("SharedWithUserId")),
                SharedWithUsername = reader.GetString(reader.GetOrdinal("SharedWithUsername")),
                SharedWithEmail = reader.GetString(reader.GetOrdinal("SharedWithEmail")),
                SharedAtUtc = reader.GetDateTime(reader.GetOrdinal("SharedAtUtc"))
            });
        }
        return results;
    }
}
