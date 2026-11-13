# Cloud File Storage System

A secure, multi-user file storage web application built on **ASP.NET Core**. Users register, sign in, upload files to **Azure Blob Storage**, and share them with other registered users — all metadata is persisted in **SQL Server** through **stored procedures only** (no Entity Framework, no ad-hoc SQL in application code).

---

## 1. Overview

| | |
|---|---|
| **Name** | Cloud File Storage System |
| **Purpose** | Secure upload, download, and sharing of files with user authentication |
| **Backend** | ASP.NET Core 8 (C#), layered architecture |
| **Data access** | ADO.NET (`SqlConnection` / `SqlCommand`) calling stored procedures exclusively |
| **File storage** | Azure Blob Storage (free tier compatible) |
| **Database** | SQL Server |
| **Auth** | Cookie-based authentication, BCrypt password hashing |
| **UI** | Razor (MVC) + Bootstrap 5, drag-and-drop upload dashboard |

## 2. Features

- **Account system** — registration with validated username/email/password, secure login, cookie session with sliding expiration.
- **Upload** — drag-and-drop or click-to-browse, live progress bar, server-side file-size and content-type enforcement, GUID-based blob naming (original file names are never used as blob names).
- **Download** — authorized streaming download through the app, or a short-lived (15-minute) SAS URL for direct-from-Azure download.
- **Sharing** — share any owned file with another registered user by username or email; revoke access at any time; shares are scoped per file/user pair.
- **Access control** — a user can only see/download files they own or that have been actively shared with them; this is enforced in the stored procedure layer (`sp_CheckFileAccess`), not just in application code.
- **Dashboard UI** — tabs for "My files" and "Shared with me", client-side search and column sorting, share dialog showing current access with one-click revoke.
- **Quality** — model validation, centralized exception-handling middleware, structured logging via `ILogger`, and an xUnit test project covering the service layer with mocked repositories.

## 3. Architecture

```
┌─────────────────────────────┐
│   CloudFileStorage.Web      │  MVC Controllers, Razor Views, Program.cs
│   (presentation layer)      │  Cookie auth, model validation, middleware
└───────────────┬──────────────┘
                 │ depends on
┌───────────────▼──────────────┐
│  CloudFileStorage.Service     │  Business rules: size/type limits,
│  (service layer)              │  ownership checks, orchestration
└───────┬───────────────┬───────┘
        │                │
┌───────▼───────┐ ┌──────▼─────────────┐
│ DataAccess     │ │ Azure Blob Storage  │
│ (ADO.NET +     │ │ (via Azure.Storage  │
│ stored procs)  │ │  .Blobs SDK)        │
└───────┬────────┘ └─────────────────────┘
        │
┌───────▼────────┐
│  SQL Server     │  Users / Files / FileShares tables
│  stored procs   │  (all access goes through sp_* procedures)
└─────────────────┘

CloudFileStorage.Core  →  shared Models, DTOs, and interfaces
                           referenced by every other project
```

**Projects**

| Project | Responsibility |
|---|---|
| `CloudFileStorage.Core` | POCO models, DTOs, and interfaces (no dependencies on the other projects) |
| `CloudFileStorage.DataAccess` | `SqlConnection`/`SqlCommand` repositories; every query is `CommandType.StoredProcedure` |
| `CloudFileStorage.Service` | Business logic: password hashing, upload validation, blob storage orchestration, ownership/authorization checks |
| `CloudFileStorage.Web` | ASP.NET Core MVC app: controllers, Razor views, cookie authentication, middleware, DI composition root |
| `CloudFileStorage.Tests` | xUnit + Moq tests for the service layer |

## 4. Technology stack

- ASP.NET Core 8 (MVC, Razor Views)
- C# 12
- Microsoft.Data.SqlClient (ADO.NET)
- SQL Server (stored procedures only — no ORM)
- Azure.Storage.Blobs SDK
- BCrypt.Net-Next (password hashing)
- Cookie authentication (`Microsoft.AspNetCore.Authentication.Cookies`)
- Bootstrap 5 + Bootstrap Icons (via CDN)
- xUnit + Moq (tests)

## 5. Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, SQL Server Express, or a full instance) — any edition works for the free-tier scope of this project
- An Azure account with a Storage Account (the **free tier / free trial credit** covers Blob Storage for development), **or** the [Azurite storage emulator](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) for fully local development
- (Optional) SQL Server Management Studio or Azure Data Studio, to run the SQL scripts

## 6. Setup

### 6.1 Clone / unzip the project

```bash
cd CloudFileStorage
```

### 6.2 Create the database

Run the two SQL scripts, in order, against your SQL Server instance:

```bash
sqlcmd -S <your-server> -i database/01_schema.sql
sqlcmd -S <your-server> -i database/02_stored_procedures.sql
```

(Or open each file in SQL Server Management Studio / Azure Data Studio and execute it.)

`01_schema.sql` creates the `CloudFileStorageDb` database and the `Users`, `Files`, and `FileShares` tables. `02_stored_procedures.sql` creates every stored procedure the app calls.

### 6.3 Create the Azure Blob Storage container

1. In the [Azure Portal](https://portal.azure.com), create a **Storage Account** (Standard performance, LRS redundancy is sufficient and free-tier eligible for light development use).
2. Under **Access keys**, copy a **Connection string**.
3. The application creates its blob container (`user-files` by default) automatically on first run (`CreateIfNotExists`), so you do not need to create it manually — just supply the connection string.

For fully local development without an Azure account, install and run [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) and use the connection string `UseDevelopmentStorage=true` (already set in `appsettings.Development.json`).

> **Note on SAS URLs:** generating a SAS link (`DownloadLink` endpoint) requires a storage account connection string that includes an account key (the standard "Connection string" from the Portal works). User-delegation-only credentials cannot generate SAS tokens through this code path.

### 6.4 Configure connection strings and secrets

**Never commit real secrets.** `appsettings.json` ships with placeholders only:

```json
"ConnectionStrings": {
  "SqlServer": "Server=__SQL_SERVER_HOST__;Database=CloudFileStorageDb;User Id=__SQL_USER__;Password=__SQL_PASSWORD__;TrustServerCertificate=True;"
},
"AzureBlobStorage": {
  "ConnectionString": "__AZURE_STORAGE_CONNECTION_STRING__",
  "ContainerName": "user-files"
}
```

For local development, either:
- edit `appsettings.Development.json` (already configured for LocalDB/Azurite), or
- use [.NET User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) (a `UserSecretsId` is already set in the `.csproj`):

```bash
cd src/CloudFileStorage.Web
dotnet user-secrets set "ConnectionStrings:SqlServer" "<your-connection-string>"
dotnet user-secrets set "AzureBlobStorage:ConnectionString" "<your-connection-string>"
```

For any other environment (staging/production), override via **environment variables** (double underscore `__` maps to the `:` section separator that ASP.NET Core configuration uses):

```bash
export ConnectionStrings__SqlServer="Server=...;Database=CloudFileStorageDb;..."
export AzureBlobStorage__ConnectionString="DefaultEndpointsProtocol=https;AccountName=...;AccountKey=...;EndpointSuffix=core.windows.net"
```

### 6.5 Run the app

```bash
cd src/CloudFileStorage.Web
dotnet restore
dotnet run
```

Navigate to the URL printed in the console (typically `https://localhost:5001` or similar). Register an account, sign in, and start uploading.

### 6.6 Run the tests

```bash
cd tests/CloudFileStorage.Tests
dotnet test
```

## 7. Configuration reference

| Key | Description | Default |
|---|---|---|
| `ConnectionStrings:SqlServer` | SQL Server connection string | placeholder — must be set |
| `AzureBlobStorage:ConnectionString` | Azure Storage (or Azurite) connection string | placeholder — must be set |
| `AzureBlobStorage:ContainerName` | Blob container name (auto-created) | `user-files` |
| `FileUpload:MaxSizeBytes` | Application-level per-file size limit | `52428800` (50 MB) |

All of the above can be overridden with environment variables using the `Section__Key` naming convention.

## 8. Endpoints

| Method | Route | Description | Auth |
|---|---|---|---|
| GET/POST | `/Account/Register` | Create an account | Anonymous |
| GET/POST | `/Account/Login` | Sign in | Anonymous |
| POST | `/Account/Logout` | Sign out | Authenticated |
| GET | `/Files` (default route) | Dashboard: owned files + files shared with you | Authenticated |
| POST | `/Files/Upload` | Upload a file (multipart/form-data) | Authenticated |
| GET | `/Files/Download/{id}` | Stream-download a file you own or that's shared with you | Authenticated + access check |
| GET | `/Files/DownloadLink/{id}` | Returns a short-lived SAS URL (JSON `{ url }`) | Authenticated + access check |
| POST | `/Files/Delete/{id}` | Soft-delete an owned file and remove its blob | Authenticated + ownership check |
| GET | `/Files/Shares/{id}` | Partial view listing current shares for an owned file | Authenticated + ownership check |
| POST | `/Shares/Create` | Share a file with another user by username/email | Authenticated + ownership check |
| POST | `/Shares/Revoke` | Revoke a user's access to a file | Authenticated + ownership check |

## 9. Security notes

- Passwords are hashed with **BCrypt** (work factor 12); the hash (which embeds its own salt) is the only thing stored.
- Authentication is **cookie-based**, `HttpOnly`, with sliding expiration; all state-changing POST actions require the anti-forgery token (`[ValidateAntiForgeryToken]`).
- **Every** data access call goes through a named stored procedure with parameterized `SqlCommand` parameters — no string-concatenated SQL anywhere, eliminating SQL injection risk from application code.
- File access is re-checked server-side on every download/share/delete request (`sp_CheckFileAccess`), not just inferred from the UI — a user cannot download a file by guessing its ID unless they own it or it's been shared with them.
- Blob names are **server-generated GUIDs**; the original file name is stored only as metadata, never used as a storage path, preventing path-traversal and name-collision issues.
- Uploads are restricted by both file size (`FileUpload:MaxSizeBytes`, enforced in `FileService`) and an allow-list of content types.
- SAS download links are **read-only** and expire after 15 minutes.
- Generic error messages are returned for authentication failures (no "username exists but password wrong" disclosure).
- No secrets are hardcoded; `appsettings.json` only contains placeholders, with real values supplied via User Secrets (dev) or environment variables (all other environments).

## 10. Troubleshooting

| Symptom | Likely cause / fix |
|---|---|
| `Missing 'ConnectionStrings:SqlServer' configuration value` on startup | Connection string not set — see §6.4 |
| `Missing 'AzureBlobStorage:ConnectionString' configuration value` on startup | Azure Storage connection string not set — see §6.3/6.4 |
| Login/Register page shows `Invalid username/email or password` for a seemingly correct account | Confirm you ran both SQL scripts; check the `Users` table was actually populated |
| Upload fails immediately with a storage error | Verify the storage connection string is valid and the account/Azurite is reachable; check `dotnet run` console logs for the underlying `Azure.RequestFailedException` |
| `DownloadLink` returns 500 / SAS generation fails | Your storage credential cannot generate SAS (e.g. using a SAS-only or user-delegation credential without an account key) — use the full account connection string from the Azure Portal, or use the `/Files/Download/{id}` streaming endpoint instead |
| File > 50 MB rejected | Raise `FileUpload:MaxSizeBytes` in configuration; also check the Kestrel/form `MultipartBodyLengthLimit` in `Program.cs` if raising above 100 MB |
| 403/Forbid on download | You are neither the owner nor an active share recipient of that file |
| Changes to stored procedures not taking effect | Re-run `02_stored_procedures.sql` — procedures are dropped and recreated (`DROP PROCEDURE IF EXISTS` pattern) each time the script runs |

## 11. Project structure

```
CloudFileStorage/
├── CloudFileStorage.sln
├── README.md
├── .gitignore
├── database/
│   ├── 01_schema.sql
│   └── 02_stored_procedures.sql
├── src/
│   ├── CloudFileStorage.Core/
│   ├── CloudFileStorage.DataAccess/
│   ├── CloudFileStorage.Service/
│   └── CloudFileStorage.Web/
└── tests/
    └── CloudFileStorage.Tests/
```
