using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.Hosting;

// Serves assembled HTML views and shared form lookup data so each service runs standalone.
public interface IFrontendPageService
{
    string? FindPage(string publicPath);
    string NotFoundPage { get; }
}

public class FrontendPageService : IFrontendPageService
{
    private readonly Dictionary<string, string> _pages = new(StringComparer.OrdinalIgnoreCase);
    public string NotFoundPage => _pages["/HTML/Shared/error-404.html"];

    public FrontendPageService(IHostEnvironment environment)
    {
        string root = Path.Combine(environment.ContentRootPath, "PageSource");
        var source = Directory
            .GetFiles(root, "*.html", SearchOption.AllDirectories)
            .ToDictionary(
                file => Path.GetRelativePath(root, file).Replace('\\', '/'),
                File.ReadAllText
            );
        var parts = new Dictionary<string, string>();
        foreach (var (file, html) in source)
        {
            foreach (
                Match part in Regex.Matches(
                    html,
                    @"<!-- part: ([\w-]+) -->\s*([\s\S]*?)\s*<!-- endpart -->"
                )
            )
                parts.Add(file + "#" + part.Groups[1].Value, part.Groups[2].Value);
        }
        foreach (var (file, html) in source)
        {
            if (!html.StartsWith("<!doctype html>", StringComparison.OrdinalIgnoreCase))
                continue;
            string complete = Regex.Replace(
                html,
                @"<!-- include: ([\w./#-]+) -->",
                m =>
                    parts.TryGetValue(m.Groups[1].Value, out var part)
                        ? part
                        : throw new InvalidDataException("Missing HTML part: " + m.Groups[1].Value)
            );
            if (complete.Contains("<!-- include:"))
                throw new InvalidDataException("Nested/incomplete HTML part in: " + file);
            _pages.Add(file == "index.html" ? "/index.html" : "/HTML/" + file, complete);
        }
        foreach (var (file, html) in source)
        {
            var owner = Regex.Match(html, @"^<!-- page: ([\w/-]+\.html) -->");
            if (owner.Success)
                _pages.Add("/HTML/" + file, _pages["/HTML/" + owner.Groups[1].Value]);
        }

        _pages["/"] = _pages["/HTML/Account/login.html"];
        _pages["/login.html"] = _pages["/HTML/Account/login.html"];
        if (_pages.TryGetValue("/index.html", out var marketPage))
        {
            _pages["/marketplace.html"] = marketPage;
        }
        else
        {
            _pages["/index.html"] = _pages["/HTML/Account/login.html"];
        }

        foreach (var role in new[] { "Admin", "Farmer", "Officer", "Supplier" })
        {
            if (_pages.TryGetValue($"/HTML/{role}/dashboard.html", out var dash))
                _pages[$"/pages/{role}/dashboard.html"] = dash;
        }
    }

    public string? FindPage(string publicPath) => _pages.GetValueOrDefault(publicPath);
}

[ApiController, AllowAnonymous, ApiExplorerSettings(IgnoreApi = true)]
public class PagesController : ControllerBase
{
    private readonly IFrontendPageService _pages;

    public PagesController(IFrontendPageService pages)
    {
        _pages = pages;
    }

    [HttpGet("/"), HttpGet("/index.html"), HttpGet("/marketplace.html"), HttpGet("/login.html")]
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

[ApiController]
[Route("api/[controller]")]
public class SetupController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult GetSetup() =>
        Ok(new { districts = Rules.Districts, units = Rules.Units });
}
