/* ===========================================================
   Cloud File Storage System - Database Schema
   Target: SQL Server 2019+
   Run this script first, then 02_stored_procedures.sql
   =========================================================== */

IF DB_ID('CloudFileStorageDb') IS NULL
BEGIN
    CREATE DATABASE CloudFileStorageDb;
END
GO

USE CloudFileStorageDb;
GO

/* -----------------------------------------------------------
   Table: Users
   ----------------------------------------------------------- */
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL DROP TABLE dbo.Users;
GO
CREATE TABLE dbo.Users
(
    UserId          INT             IDENTITY(1,1)   NOT NULL,
    Username        NVARCHAR(50)    NOT NULL,
    Email           NVARCHAR(256)   NOT NULL,
    PasswordHash    NVARCHAR(200)   NOT NULL,   -- BCrypt hash, includes salt
    CreatedAtUtc    DATETIME2       NOT NULL    CONSTRAINT DF_Users_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    IsActive        BIT             NOT NULL    CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserId),
    CONSTRAINT UQ_Users_Username UNIQUE (Username),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);
GO

/* -----------------------------------------------------------
   Table: Files
   Each row is metadata for one blob stored in Azure Blob Storage.
   ----------------------------------------------------------- */
IF OBJECT_ID('dbo.Files', 'U') IS NOT NULL DROP TABLE dbo.Files;
GO
CREATE TABLE dbo.Files
(
    FileId              UNIQUEIDENTIFIER    NOT NULL    CONSTRAINT DF_Files_FileId DEFAULT (NEWID()),
    OwnerUserId         INT                 NOT NULL,
    BlobName            NVARCHAR(300)       NOT NULL,   -- GUID-based server-generated blob name
    OriginalFileName    NVARCHAR(260)       NOT NULL,
    ContentType         NVARCHAR(150)       NOT NULL,
    SizeBytes           BIGINT              NOT NULL,
    UploadedAtUtc       DATETIME2           NOT NULL    CONSTRAINT DF_Files_UploadedAtUtc DEFAULT (SYSUTCDATETIME()),
    IsDeleted           BIT                 NOT NULL    CONSTRAINT DF_Files_IsDeleted DEFAULT (0),
    CONSTRAINT PK_Files PRIMARY KEY CLUSTERED (FileId),
    CONSTRAINT FK_Files_Users FOREIGN KEY (OwnerUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_Files_BlobName UNIQUE (BlobName)
);
GO
CREATE NONCLUSTERED INDEX IX_Files_OwnerUserId ON dbo.Files(OwnerUserId) WHERE IsDeleted = 0;
GO

/* -----------------------------------------------------------
   Table: FileShares
   A row grants SharedWithUserId access to FileId.
   Revocation deletes (or soft-marks) the row.
   ----------------------------------------------------------- */
IF OBJECT_ID('dbo.FileShares', 'U') IS NOT NULL DROP TABLE dbo.FileShares;
GO
CREATE TABLE dbo.FileShares
(
    ShareId             INT                 IDENTITY(1,1)   NOT NULL,
    FileId              UNIQUEIDENTIFIER    NOT NULL,
    SharedWithUserId    INT                 NOT NULL,
    SharedByUserId      INT                 NOT NULL,
    SharedAtUtc         DATETIME2           NOT NULL    CONSTRAINT DF_FileShares_SharedAtUtc DEFAULT (SYSUTCDATETIME()),
    RevokedAtUtc        DATETIME2           NULL,
    CONSTRAINT PK_FileShares PRIMARY KEY CLUSTERED (ShareId),
    CONSTRAINT FK_FileShares_Files FOREIGN KEY (FileId) REFERENCES dbo.Files(FileId),
    CONSTRAINT FK_FileShares_SharedWithUser FOREIGN KEY (SharedWithUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_FileShares_SharedByUser FOREIGN KEY (SharedByUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_FileShares_File_User UNIQUE (FileId, SharedWithUserId)
);
GO
CREATE NONCLUSTERED INDEX IX_FileShares_SharedWithUserId ON dbo.FileShares(SharedWithUserId) WHERE RevokedAtUtc IS NULL;
GO

PRINT 'Schema created successfully.';
GO
