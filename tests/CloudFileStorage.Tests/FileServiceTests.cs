using CloudFileStorage.Core.Interfaces;
using CloudFileStorage.Core.Models;
using CloudFileStorage.Service;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CloudFileStorage.Tests;

public class FileServiceTests
{
    private readonly Mock<IFileRepository> _fileRepo = new();
    private readonly Mock<IBlobStorageService> _blobStorage = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly FileService _sut;

    public FileServiceTests()
    {
        var configValues = new Dictionary<string, string?> { { "FileUpload:MaxSizeBytes", "1000" } };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(configValues).Build();

        _sut = new FileService(_fileRepo.Object, _blobStorage.Object, _userRepo.Object,
            configuration, NullLogger<FileService>.Instance);
    }

    [Fact]
    public async Task UploadAsync_RejectsFileOverSizeLimit()
    {
        using var stream = new MemoryStream(new byte[10]);

        var result = await _sut.UploadAsync(1, "big.pdf", "application/pdf", 5000, stream);

        Assert.False(result.Success);
        Assert.Contains("exceeds the maximum", result.Error);
        _blobStorage.Verify(b => b.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UploadAsync_RejectsDisallowedContentType()
    {
        using var stream = new MemoryStream(new byte[10]);

        var result = await _sut.UploadAsync(1, "script.exe", "application/x-msdownload", 10, stream);

        Assert.False(result.Success);
        Assert.Contains("not allowed", result.Error);
    }

    [Fact]
    public async Task UploadAsync_WithValidFile_UploadsToBlobAndSavesMetadata()
    {
        using var stream = new MemoryStream(new byte[10]);
        _blobStorage.Setup(b => b.UploadAsync(It.IsAny<string>(), stream, "application/pdf"))
            .ReturnsAsync("https://blob/container/file");
        _fileRepo.Setup(r => r.CreateFileAsync(1, It.IsAny<string>(), "doc.pdf", "application/pdf", 10))
            .ReturnsAsync(new FileItem { FileId = Guid.NewGuid(), OwnerUserId = 1, OriginalFileName = "doc.pdf" });

        var result = await _sut.UploadAsync(1, "doc.pdf", "application/pdf", 10, stream);

        Assert.True(result.Success);
        Assert.Equal("doc.pdf", result.File!.OriginalFileName);
    }

    [Fact]
    public async Task UploadAsync_WhenMetadataSaveFails_RollsBackBlob()
    {
        using var stream = new MemoryStream(new byte[10]);
        _blobStorage.Setup(b => b.UploadAsync(It.IsAny<string>(), stream, "application/pdf"))
            .ReturnsAsync("https://blob/container/file");
        _fileRepo.Setup(r => r.CreateFileAsync(1, It.IsAny<string>(), "doc.pdf", "application/pdf", 10))
            .ReturnsAsync((FileItem?)null);

        var result = await _sut.UploadAsync(1, "doc.pdf", "application/pdf", 10, stream);

        Assert.False(result.Success);
        _blobStorage.Verify(b => b.DeleteAsync(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenRequesterIsNotOwner_ReturnsFailureWithoutDeletingBlob()
    {
        var fileId = Guid.NewGuid();
        _fileRepo.Setup(r => r.GetByIdAsync(fileId))
            .ReturnsAsync(new FileItem { FileId = fileId, OwnerUserId = 99, BlobName = "abc" });

        var result = await _sut.DeleteAsync(fileId, ownerUserId: 1);

        Assert.False(result.Success);
        _blobStorage.Verify(b => b.DeleteAsync(It.IsAny<string>()), Times.Never);
    }
}
