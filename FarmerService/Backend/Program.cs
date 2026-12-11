using AgriConnect.Hosting;
using FarmerService.Data;
using FarmerService.IServices;
using FarmerService.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(
    new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory }
);

// Database: every role writes only to its own database.
builder.Services.AddDbContext<FarmerDbContext>(options =>
    ApiSetup.UseOwnedDatabase(options, builder.Configuration, "Farmer")
);

// JWT authentication and service-to-service HTTP.
builder.AddAgriHttp();
builder.Services.AddAgriAuthentication(builder.Configuration);
builder.Services.AddScoped<ISessionValidator, FarmerSessionValidator>();

// Dependency injection: one interface and service per feature.
builder.Services.AddSingleton<IFrontendPageService, FrontendPageService>();
builder.Services.AddScoped<ICropListingService, CropListingService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IFarmerAuthService, FarmerAuthService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ISupplyRequestService, SupplyRequestService>();

// Controllers and API documentation.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
var app = builder.Build();
await app.PrepareDatabaseAsync<FarmerDbContext>();
using (var scope = app.Services.CreateScope())
{
    await LocalAuthStore.EnsureTablesAsync(scope.ServiceProvider.GetRequiredService<FarmerDbContext>());
}
app.UseMiddleware<ApiErrorMiddleware>();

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
        && !new[] { "/api", "/internal", "/CSS", "/JavaScript", "/Assets", "/openapi", "/scalar" }
            .Any(prefix => http.Request.Path.StartsWithSegments(prefix))
    )
    {
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.WriteAsync(pages.NotFoundPage);
    }
});

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider
    {
        Mappings = { [".avif"] = "image/avif", [".webp"] = "image/webp" },
    },
});
app.UseRouting();
app.UseCors("StandalonePeers");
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
