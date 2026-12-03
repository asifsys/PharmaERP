

using PharmaERP.Web.Services;
using PharmaERP.Web.Services.Api;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// 1. Register IHttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Gateway URL should be configured per environment.
var gatewayUrl = builder.Configuration["Gateway:BaseUrl"] ?? throw new InvalidOperationException("Gateway URL is missing.");

builder.Services.AddHttpClient<DashboardApiService>(client =>
{
    client.BaseAddress = new Uri(gatewayUrl);

    client.Timeout = TimeSpan.FromSeconds(10);
});

// Product API

//builder.Services.AddHttpClient<ProductApiClient>(client =>
//{
//    client.BaseAddress = new Uri(builder.Configuration["Gateway:ProductUrl"]!);

//    client.Timeout = TimeSpan.FromSeconds(30);
//});

builder.Services.AddHttpClient<ProductApiClient>(client =>
{
    var productUrl = builder.Configuration["Gateway:ProductUrl"];

    if (string.IsNullOrWhiteSpace(productUrl))
        throw new InvalidOperationException(
            "Gateway:ProductUrl is missing from configuration.");

    client.BaseAddress = new Uri(productUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
