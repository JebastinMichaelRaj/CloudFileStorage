using System.Data;
using CloudFileStorage.Core.Interfaces;
using CloudFileStorage.Core.Models;
using Microsoft.Data.SqlClient;

namespace CloudFileStorage.DataAccess;

public class FileRepository : IFileRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public FileRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<FileItem?> CreateFileAsync(int ownerUserId, string blobName, string originalFileName,
        string contentType, long sizeBytes)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_CreateFile", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@OwnerUserId", ownerUserId);
        command.Parameters.AddWithValue("@BlobName", blobName);
        command.Parameters.AddWithValue("@OriginalFileName", originalFileName);
        command.Parameters.AddWithValue("@ContentType", contentType);
        command.Parameters.AddWithValue("@SizeBytes", sizeBytes);

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapFile(reader) : null;
    }

    public async Task<FileItem?> GetByIdAsync(Guid fileId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_GetFileById", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@FileId", fileId);

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapFile(reader) : null;
    }

    public async Task<IReadOnlyList<FileItem>> GetByOwnerAsync(int ownerUserId)
    {
        var results = new List<FileItem>();
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_GetFilesByOwner", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@OwnerUserId", ownerUserId);

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(MapFile(reader));
        }
        return results;
    }

    public async Task<IReadOnlyList<FileItem>> GetSharedWithUserAsync(int userId)
    {
        var results = new List<FileItem>();
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_GetFilesSharedWithUser", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@UserId", userId);

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var file = MapFile(reader);
            file.OwnerUsername = reader.GetString(reader.GetOrdinal("OwnerUsername"));
            results.Add(file);
        }
        return results;
    }

    public async Task<bool> DeleteFileAsync(Guid fileId, int ownerUserId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_DeleteFile", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@FileId", fileId);
        command.Parameters.AddWithValue("@OwnerUserId", ownerUserId);

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    public async Task<bool> CheckAccessAsync(Guid fileId, int userId)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var command = new SqlCommand("dbo.sp_CheckFileAccess", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@FileId", fileId);
        command.Parameters.AddWithValue("@UserId", userId);

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return result != null;
    }

    private static FileItem MapFile(SqlDataReader reader) => new FileItem
    {
        FileId = reader.GetGuid(reader.GetOrdinal("FileId")),
        OwnerUserId = reader.GetInt32(reader.GetOrdinal("OwnerUserId")),
        BlobName = reader.GetString(reader.GetOrdinal("BlobName")),
        OriginalFileName = reader.GetString(reader.GetOrdinal("OriginalFileName")),
        ContentType = reader.GetString(reader.GetOrdinal("ContentType")),
        SizeBytes = reader.GetInt64(reader.GetOrdinal("SizeBytes")),
        UploadedAtUtc = reader.GetDateTime(reader.GetOrdinal("UploadedAtUtc")),
        IsDeleted = reader.GetBoolean(reader.GetOrdinal("IsDeleted"))
    };
}
