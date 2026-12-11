using System.Text.RegularExpressions;
using AdminService.IServices;

namespace AdminService.Services;

// Assemble the team's HTML files once. A URL can only look up a finished page in this dictionary.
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
            // Each part contains original markup for a panel, form, header or footer.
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
            // A direct link to a panel opens its full dashboard. JS selects that panel or form.
            var owner = Regex.Match(html, @"^<!-- page: ([\w/-]+\.html) -->");
            if (owner.Success)
                _pages.Add("/HTML/" + file, _pages["/HTML/" + owner.Groups[1].Value]);
        }
        _pages.Add("/", _pages["/HTML/Account/login.html"]);
        _pages.Add("/index.html", _pages["/HTML/Account/login.html"]);
        _pages.Add("/login.html", _pages["/HTML/Account/login.html"]);
        _pages.Add("/pages/Admin/dashboard.html", _pages["/HTML/Admin/dashboard.html"]);
    }

    public string? FindPage(string publicPath) => _pages.GetValueOrDefault(publicPath);
}
