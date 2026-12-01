using System.Threading.RateLimiting;
using AdminService.Data;
using AdminService.IServices;
using AdminService.Services;
using AgriConnect.Hosting;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(
    new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory }
);

// Database: every role writes only to its own database.
builder.Services.AddDbContext<AdminDbContext>(options =>
    ApiSetup.UseOwnedDatabase(options, builder.Configuration, "Admin")
);

// JWT authentication and service-to-service HTTP.
builder.AddAgriHttp();
builder.Services.AddAgriAuthentication(builder.Configuration);
builder.Services.AddScoped<ISessionValidator, LocalSessionValidator>();

// Dependency injection: one interface and service per feature.
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReportsService, ReportsService>();
builder.Services.AddScoped<IUserService, UserService>();

// Controllers and API documentation.
builder.Services.AddSingleton<IFrontendPageService, FrontendPageService>();
builder.Services.AddScoped<IPasswordRecoveryService, PasswordRecoveryService>();

// Throttle requests and redemption attempts on this local classroom host.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(
        "account-recovery",
        ctx =>
            RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 15,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }
            )
    );
});
builder.Services.AddControllers();
builder.Services.AddOpenApi();
var app = builder.Build();
await app.PrepareDatabaseAsync<AdminDbContext>();
await AccountSetup.SeedAsync(app);
app.UseMiddleware<ApiErrorMiddleware>();

// Validate all file references at startup rather than on a student's first click.
var pages = app.Services.GetRequiredService<IFrontendPageService>();
app.UseStatusCodePages(async ctx =>
{
    var http = ctx.HttpContext;
    string path = http.Request.Path.Value ?? "/";
    if (
        http.Response.StatusCode == 404
        && HttpMethods.IsGet(http.Request.Method)
        && (
            path.EndsWith(".html", StringComparison.OrdinalIgnoreCase)
            || (
                !Path.HasExtension(path)
                && http.Request.Headers.Accept.ToString().Contains("text/html")
            )
        )
        && !new[]
        {
            "/api",
            "/svc",
            "/internal",
            "/CSS",
            "/JavaScript",
            "/Assets",
            "/openapi",
            "/scalar",
        }.Any(prefix => http.Request.Path.StartsWithSegments(prefix))
    )
    {
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.WriteAsync(pages.NotFoundPage);
    }
});
var staticFileOptions = new StaticFileOptions
{
    ContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider
    {
        Mappings =
        {
            [".avif"] = "image/avif",
            [".webp"] = "image/webp",
        },
    },
};
app.UseStaticFiles(staticFileOptions);
app.UseRouting();
app.UseCors("StandalonePeers");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("EnableOpenApi"))
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/scalar", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();
}
app.OpenBrowserOnStart();
await app.RunAsync();
