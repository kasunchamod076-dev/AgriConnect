using AgriConnect.Hosting;
<<<<<<< HEAD:SupplierService/Backend/Program.cs
using Scalar.AspNetCore;
using SupplierService.Data;
using SupplierService.IServices;
using SupplierService.Services;
=======
using FarmerService.Data;
using FarmerService.IServices;
using FarmerService.Services;
using Scalar.AspNetCore;
>>>>>>> feature/farmers:Backend/Program.cs

var builder = WebApplication.CreateBuilder(
    new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory }
);

// Database: every role writes only to its own database.
<<<<<<< HEAD:SupplierService/Backend/Program.cs
builder.Services.AddDbContext<SupplierDbContext>(options =>
    ApiSetup.UseOwnedDatabase(options, builder.Configuration, "Supplier")
=======
builder.Services.AddDbContext<FarmerDbContext>(options =>
    ApiSetup.UseOwnedDatabase(options, builder.Configuration, "Farmer")
>>>>>>> feature/farmers:Backend/Program.cs
);

// JWT authentication and service-to-service HTTP.
builder.AddAgriHttp();
builder.Services.AddAgriAuthentication(builder.Configuration);
<<<<<<< HEAD:SupplierService/Backend/Program.cs
builder.Services.AddScoped<ISessionValidator, SupplierSessionValidator>();

// Dependency injection: one interface and service per feature.
builder.Services.AddSingleton<IFrontendPageService, FrontendPageService>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IQuotationService, QuotationService>();
builder.Services.AddScoped<ISupplierAuthService, SupplierAuthService>();
builder.Services.AddScoped<ISupplierDashboardService, SupplierDashboardService>();
=======
builder.Services.AddScoped<ISessionValidator, FarmerSessionValidator>();

// Dependency injection: one interface and service per feature.
builder.Services.AddSingleton<IFrontendPageService, FrontendPageService>();
builder.Services.AddScoped<ICropListingService, CropListingService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IFarmerAuthService, FarmerAuthService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ISupplyRequestService, SupplyRequestService>();
>>>>>>> feature/farmers:Backend/Program.cs

// Controllers and API documentation.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
var app = builder.Build();
<<<<<<< HEAD:SupplierService/Backend/Program.cs
await app.PrepareDatabaseAsync<SupplierDbContext>();
using (var scope = app.Services.CreateScope())
{
    await LocalAuthStore.EnsureTablesAsync(scope.ServiceProvider.GetRequiredService<SupplierDbContext>());
=======
await app.PrepareDatabaseAsync<FarmerDbContext>();
using (var scope = app.Services.CreateScope())
{
    await LocalAuthStore.EnsureTablesAsync(scope.ServiceProvider.GetRequiredService<FarmerDbContext>());
>>>>>>> feature/farmers:Backend/Program.cs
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
