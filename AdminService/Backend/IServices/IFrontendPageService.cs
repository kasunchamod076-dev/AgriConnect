namespace AdminService.IServices;

// The controller calls this interface for frontend page; Program.cs selects the implementation.
public interface IFrontendPageService
{
    string? FindPage(string publicPath);
    string NotFoundPage { get; }
}
