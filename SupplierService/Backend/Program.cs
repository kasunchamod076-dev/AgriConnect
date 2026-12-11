using AgriConnect.Hosting;
using Scalar.AspNetCore;
using SupplierService.Data;
using SupplierService.IServices;
using SupplierService.Services;
>>>>>>> development

var builder = WebApplication.CreateBuilder(
    new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory }
);

// Database: every role writes only to its own database.
builder.Services.AddDbContext<SupplierDbContext>(options =>
    ApiSetup.UseOwnedDatabase(options, builder.Configuration, "Supplier")
>>>>>>> development
);

// JWT authentication and service-to-service HTTP.
builder.AddAgriHttp();
builder.Services.AddAgriAuthentication(builder.Configuration);
builder.Services.AddScoped<ISessionValidator, SupplierSessionValidator>();

// Dependency injection: one interface and service per feature.
builder.Services.AddSingleton<IFrontendPageService, FrontendPageService>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IQuotationService, QuotationService>();
builder.Services.AddScoped<ISupplierAuthService, SupplierAuthService>();
builder.Services.AddScoped<ISupplierDashboardService, SupplierDashboardService>();
>>>>>>> development

// Controllers and API documentation.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
var app = builder.Build();
await app.PrepareDatabaseAsync<SupplierDbContext>();
using (var scope = app.Services.CreateScope())
{
    await LocalAuthStore.EnsureTablesAsync(scope.ServiceProvider.GetRequiredService<SupplierDbContext>());
>>>>>>> development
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
