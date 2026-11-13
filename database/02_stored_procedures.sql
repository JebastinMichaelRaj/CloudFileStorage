/* ===========================================================
   Cloud File Storage System - Stored Procedures
   Run after 01_schema.sql. All data access from the app goes
   through these procedures only (no Entity Framework, no ad-hoc SQL).
   =========================================================== */
USE CloudFileStorageDb;
GO

/* ---------------- Users ---------------- */

IF OBJECT_ID('dbo.sp_CreateUser', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateUser;
GO
CREATE PROCEDURE dbo.sp_CreateUser
    @Username       NVARCHAR(50),
    @Email          NVARCHAR(256),
    @PasswordHash   NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Users WHERE Username = @Username OR Email = @Email)
    BEGIN
        RAISERROR('Username or email already exists.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.Users (Username, Email, PasswordHash)
    OUTPUT INSERTED.UserId, INSERTED.Username, INSERTED.Email, INSERTED.CreatedAtUtc
    VALUES (@Username, @Email, @PasswordHash);
END
GO

IF OBJECT_ID('dbo.sp_GetUserByUsername', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetUserByUsername;
GO
CREATE PROCEDURE dbo.sp_GetUserByUsername
    @Username NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, Username, Email, PasswordHash, CreatedAtUtc, IsActive
    FROM dbo.Users
    WHERE Username = @Username AND IsActive = 1;
END
GO

IF OBJECT_ID('dbo.sp_GetUserById', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetUserById;
GO
CREATE PROCEDURE dbo.sp_GetUserById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, Username, Email, PasswordHash, CreatedAtUtc, IsActive
    FROM dbo.Users
    WHERE UserId = @UserId AND IsActive = 1;
END
GO

IF OBJECT_ID('dbo.sp_FindUserByUsernameOrEmail', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_FindUserByUsernameOrEmail;
GO
CREATE PROCEDURE dbo.sp_FindUserByUsernameOrEmail
    @UsernameOrEmail NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, Username, Email, PasswordHash, CreatedAtUtc, IsActive
    FROM dbo.Users
    WHERE (Username = @UsernameOrEmail OR Email = @UsernameOrEmail) AND IsActive = 1;
END
GO

/* ---------------- Files ---------------- */

IF OBJECT_ID('dbo.sp_CreateFile', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateFile;
GO
CREATE PROCEDURE dbo.sp_CreateFile
    @OwnerUserId        INT,
    @BlobName            NVARCHAR(300),
    @OriginalFileName    NVARCHAR(260),
    @ContentType         NVARCHAR(150),
    @SizeBytes           BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @NewFileId UNIQUEIDENTIFIER = NEWID();

    INSERT INTO dbo.Files (FileId, OwnerUserId, BlobName, OriginalFileName, ContentType, SizeBytes)
    OUTPUT INSERTED.FileId, INSERTED.OwnerUserId, INSERTED.BlobName, INSERTED.OriginalFileName,
           INSERTED.ContentType, INSERTED.SizeBytes, INSERTED.UploadedAtUtc, INSERTED.IsDeleted
    VALUES (@NewFileId, @OwnerUserId, @BlobName, @OriginalFileName, @ContentType, @SizeBytes);
END
GO

IF OBJECT_ID('dbo.sp_GetFileById', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetFileById;
GO
CREATE PROCEDURE dbo.sp_GetFileById
    @FileId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT FileId, OwnerUserId, BlobName, OriginalFileName, ContentType, SizeBytes, UploadedAtUtc, IsDeleted
    FROM dbo.Files
    WHERE FileId = @FileId AND IsDeleted = 0;
END
GO

IF OBJECT_ID('dbo.sp_GetFilesByOwner', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetFilesByOwner;
GO
CREATE PROCEDURE dbo.sp_GetFilesByOwner
    @OwnerUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT FileId, OwnerUserId, BlobName, OriginalFileName, ContentType, SizeBytes, UploadedAtUtc, IsDeleted
    FROM dbo.Files
    WHERE OwnerUserId = @OwnerUserId AND IsDeleted = 0
    ORDER BY UploadedAtUtc DESC;
END
GO

IF OBJECT_ID('dbo.sp_GetFilesSharedWithUser', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetFilesSharedWithUser;
GO
CREATE PROCEDURE dbo.sp_GetFilesSharedWithUser
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT f.FileId, f.OwnerUserId, f.BlobName, f.OriginalFileName, f.ContentType, f.SizeBytes,
           f.UploadedAtUtc, f.IsDeleted, u.Username AS OwnerUsername, s.SharedAtUtc
    FROM dbo.Files f
    INNER JOIN dbo.FileShares s ON s.FileId = f.FileId
    INNER JOIN dbo.Users u ON u.UserId = f.OwnerUserId
    WHERE s.SharedWithUserId = @UserId
      AND s.RevokedAtUtc IS NULL
      AND f.IsDeleted = 0
    ORDER BY s.SharedAtUtc DESC;
END
GO

IF OBJECT_ID('dbo.sp_DeleteFile', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_DeleteFile;
GO
CREATE PROCEDURE dbo.sp_DeleteFile
    @FileId        UNIQUEIDENTIFIER,
    @OwnerUserId   INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Files
    SET IsDeleted = 1
    WHERE FileId = @FileId AND OwnerUserId = @OwnerUserId;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

/* ---------------- Shares ---------------- */

IF OBJECT_ID('dbo.sp_CreateShare', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_CreateShare;
GO
CREATE PROCEDURE dbo.sp_CreateShare
    @FileId             UNIQUEIDENTIFIER,
    @SharedWithUserId   INT,
    @SharedByUserId     INT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.FileShares WHERE FileId = @FileId AND SharedWithUserId = @SharedWithUserId)
    BEGIN
        -- Re-activate a previously revoked share instead of duplicating
        UPDATE dbo.FileShares
        SET RevokedAtUtc = NULL, SharedAtUtc = SYSUTCDATETIME(), SharedByUserId = @SharedByUserId
        WHERE FileId = @FileId AND SharedWithUserId = @SharedWithUserId;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.FileShares (FileId, SharedWithUserId, SharedByUserId)
        VALUES (@FileId, @SharedWithUserId, @SharedByUserId);
    END

    SELECT ShareId, FileId, SharedWithUserId, SharedByUserId, SharedAtUtc
    FROM dbo.FileShares
    WHERE FileId = @FileId AND SharedWithUserId = @SharedWithUserId;
END
GO

IF OBJECT_ID('dbo.sp_RevokeShare', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_RevokeShare;
GO
CREATE PROCEDURE dbo.sp_RevokeShare
    @FileId             UNIQUEIDENTIFIER,
    @SharedWithUserId   INT,
    @RequestingUserId   INT
AS
BEGIN
    SET NOCOUNT ON;
    -- Only the file owner may revoke a share
    UPDATE s
    SET s.RevokedAtUtc = SYSUTCDATETIME()
    FROM dbo.FileShares s
    INNER JOIN dbo.Files f ON f.FileId = s.FileId
    WHERE s.FileId = @FileId
      AND s.SharedWithUserId = @SharedWithUserId
      AND f.OwnerUserId = @RequestingUserId
      AND s.RevokedAtUtc IS NULL;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

IF OBJECT_ID('dbo.sp_GetSharesForFile', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_GetSharesForFile;
GO
CREATE PROCEDURE dbo.sp_GetSharesForFile
    @FileId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.ShareId, s.FileId, s.SharedWithUserId, u.Username AS SharedWithUsername,
           u.Email AS SharedWithEmail, s.SharedAtUtc
    FROM dbo.FileShares s
    INNER JOIN dbo.Users u ON u.UserId = s.SharedWithUserId
    WHERE s.FileId = @FileId AND s.RevokedAtUtc IS NULL
    ORDER BY s.SharedAtUtc DESC;
END
GO

IF OBJECT_ID('dbo.sp_CheckFileAccess', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_CheckFileAccess;
GO
CREATE PROCEDURE dbo.sp_CheckFileAccess
    @FileId   UNIQUEIDENTIFIER,
    @UserId   INT
AS
BEGIN
    SET NOCOUNT ON;
    -- Returns 1 row if the user owns the file OR has an active share; empty otherwise
    SELECT TOP 1 1 AS HasAccess
    FROM dbo.Files f
    WHERE f.FileId = @FileId AND f.IsDeleted = 0
      AND (
            f.OwnerUserId = @UserId
            OR EXISTS (
                SELECT 1 FROM dbo.FileShares s
                WHERE s.FileId = f.FileId AND s.SharedWithUserId = @UserId AND s.RevokedAtUtc IS NULL
            )
          );
END
GO

PRINT 'Stored procedures created successfully.';
GO
