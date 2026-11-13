using System.Security.Claims;
using CloudFileStorage.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloudFileStorage.Web.Controllers;

[Authorize]
public class FilesController : Controller
{
    private readonly IFileService _fileService;
    private readonly IShareService _shareService;
    private readonly IFileRepository _fileRepository;
    private readonly ILogger<FilesController> _logger;

    public FilesController(
        IFileService fileService,
        IShareService shareService,
        IFileRepository fileRepository,
        ILogger<FilesController> logger)
    {
        _fileService = fileService;
        _shareService = shareService;
        _fileRepository = fileRepository;
        _logger = logger;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var myFiles = await _fileService.GetMyFilesAsync(CurrentUserId);
        var sharedWithMe = await _fileService.GetSharedWithMeAsync(CurrentUserId);

        ViewBag.MyFiles = myFiles;
        ViewBag.SharedWithMe = sharedWithMe;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(104_857_600)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please choose a file to upload.";
            return RedirectToAction(nameof(Index));
        }

        await using var stream = file.OpenReadStream();
        var (success, error, _) = await _fileService.UploadAsync(
            CurrentUserId, file.FileName, file.ContentType, file.Length, stream);

        TempData[success ? "Success" : "Error"] = success ? "File uploaded." : error;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Download(Guid id)
    {
        var (authorized, file) = await _fileService.GetFileForDownloadAsync(id, CurrentUserId);
        if (!authorized || file == null)
        {
            return Forbid();
        }

        var stream = await _fileService.DownloadStreamAsync(file.BlobName);
        return File(stream, string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType,
            file.OriginalFileName);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadLink(Guid id)
    {
        var url = await _fileService.GetSasDownloadUrlAsync(id, CurrentUserId);
        if (url == null)
        {
            return Forbid();
        }
        return Json(new { url });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (success, error) = await _fileService.DeleteAsync(id, CurrentUserId);
        TempData[success ? "Success" : "Error"] = success ? "File deleted." : error;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Shares(Guid id)
    {
        var shares = await _shareService.GetSharesForFileAsync(id, CurrentUserId, _fileRepository);
        return PartialView("_SharesPartial", shares);
    }
}
