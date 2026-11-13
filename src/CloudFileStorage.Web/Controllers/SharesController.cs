using System.Security.Claims;
using CloudFileStorage.Core.DTOs;
using CloudFileStorage.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloudFileStorage.Web.Controllers;

[Authorize]
public class SharesController : Controller
{
    private readonly IShareService _shareService;

    public SharesController(IShareService shareService)
    {
        _shareService = shareService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ShareFileRequest request)
    {
        var (success, error) = await _shareService.ShareFileAsync(request.FileId, CurrentUserId, request.UsernameOrEmail);
        TempData[success ? "Success" : "Error"] = success ? "File shared." : error;
        return RedirectToAction("Index", "Files");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(RevokeShareRequest request)
    {
        var (success, error) = await _shareService.RevokeShareAsync(request.FileId, CurrentUserId, request.SharedWithUserId);
        TempData[success ? "Success" : "Error"] = success ? "Access revoked." : error;
        return RedirectToAction("Index", "Files");
    }
}
