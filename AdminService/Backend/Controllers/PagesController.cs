using AdminService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

// These pages contain no private records. Their data still comes from the protected role APIs.
[ApiController, AllowAnonymous, ApiExplorerSettings(IgnoreApi = true)]
public class PagesController : ControllerBase
{
    private readonly IFrontendPageService _pages;

    public PagesController(IFrontendPageService pages)
    {
        _pages = pages;
    }

    [HttpGet("/"), HttpGet("/index.html"), HttpGet("/login.html")]
    [HttpGet("/pages/{areaName}/dashboard.html"), HttpGet("/HTML/{areaName}/{fileName}.html")]
    public ContentResult Show()
    {
        string path = Request.Path.Value ?? "/";
        var page = _pages.FindPage(path);
        bool missing =
            page == null
            || path.Equals("/HTML/Shared/error-404.html", StringComparison.OrdinalIgnoreCase);
        return new ContentResult
        {
            Content = missing ? _pages.NotFoundPage : page,
            ContentType = "text/html; charset=utf-8",
            StatusCode = missing ? 404 : 200,
        };
    }
}
