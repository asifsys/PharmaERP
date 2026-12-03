
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using PharmaERP.Web.Models.Products;

namespace PharmaERP.Web.Services;

public sealed class ProductApiClient
{
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _context;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

    public ProductApiClient(HttpClient http, IHttpContextAccessor context)
    {
        _http = http;
        _context = context;
    }

    // -------------------------------------------------------
    // GET: api/products
    // -------------------------------------------------------
    public async Task<PagedResultViewModel> SearchAsync(ProductQueryViewModel query, CancellationToken ct = default)
    {
        var parameters = new Dictionary<string, string?>
        {
            ["Search"] = query.Search,
            ["ProductCategoryId"] =
                query.ProductCategoryId?.ToString(),

            ["ProductType"] =
                query.ProductType?.ToString(),

            ["IsActive"] =
                query.IsActive?.ToString(),

            ["Page"] = query.Page.ToString(),
            ["PageSize"] = query.PageSize.ToString(),
            ["SortBy"] = query.SortBy,
            ["SortDirection"] = query.SortDirection
        };

        var url = QueryHelpers.AddQueryString("api/products", parameters);

        using var response = await SendAsync(HttpMethod.Get, url, null, ct);

        await EnsureSuccessAsync(response, ct);

        var result =
            await response.Content.ReadFromJsonAsync<
                PagedResult<ProductResponseViewModel>>(
                    JsonOptions, ct);

        result ??= new PagedResult<ProductResponseViewModel>(
            [], 1, query.PageSize, 0, 0);

        return new PagedResultViewModel
        {
            Items = result.Items,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages,
            Page = result.Page
        };
    }

    // -------------------------------------------------------
    // GET: api/products/{id}
    // -------------------------------------------------------
    public async Task<ProductResponseViewModel?> GetAsync(int id, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            HttpMethod.Get, $"api/products/{id}", null, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response, ct);

        return await response.Content.ReadFromJsonAsync<
            ProductResponseViewModel>(JsonOptions, ct);
    }

    // -------------------------------------------------------
    // GET: api/products/dashboard-summary
    // -------------------------------------------------------
    public async Task<ProductDashboardSummaryViewModel?> GetDashboardSummaryAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "api/products/dashboard-summary", null, ct);

        await EnsureSuccessAsync(response, ct);

        return await response.Content.ReadFromJsonAsync<ProductDashboardSummaryViewModel>(JsonOptions, ct);
    }

    // -------------------------------------------------------
    // GET: api/product-categories?activeOnly=true
    // -------------------------------------------------------
    public async Task<IReadOnlyList<ProductCategoryViewModel>> CategoriesAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "api/product-categories?activeOnly=true", null, ct);

        await EnsureSuccessAsync(response, ct);

        return await response.Content.ReadFromJsonAsync<List<ProductCategoryViewModel>>(JsonOptions, ct) ?? [];
    }

    // -------------------------------------------------------
    // POST: api/products
    // -------------------------------------------------------
    public async Task<ProductResponseViewModel>
        CreateAsync(
            ProductFormViewModel model,
            CancellationToken ct = default)
    {
        var request = new
        {
            model.ProductCode,
            model.ProductName,
            model.GenericName,
            model.BrandName,
            model.ProductCategoryId,
            model.ProductType,
            model.DosageForm,
            model.Strength,
            model.UnitOfMeasure,
            model.Manufacturer,
            model.StorageCondition,
            model.HSNCode,
            model.GstPercent,
            model.Barcode,
            model.IsPrescriptionRequired
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            "api/products",
            request,
            ct);

        await EnsureSuccessAsync(response, ct);

        return await response.Content.ReadFromJsonAsync<
            ProductResponseViewModel>(
                JsonOptions, ct)
            ?? throw new InvalidOperationException(
                "Product API returned an empty response.");
    }

    // -------------------------------------------------------
    // PUT: api/products/{id}
    // -------------------------------------------------------
    public async Task<ProductResponseViewModel?> UpdateAsync(
        int id,
        ProductFormViewModel model,
        CancellationToken ct = default)
    {
        var request = new
        {
            model.ProductCode,
            model.ProductName,
            model.GenericName,
            model.BrandName,
            model.ProductCategoryId,
            model.ProductType,
            model.DosageForm,
            model.Strength,
            model.UnitOfMeasure,
            model.Manufacturer,
            model.StorageCondition,
            model.HSNCode,
            model.GstPercent,
            model.Barcode,
            model.IsPrescriptionRequired,
            model.IsActive
        };

        using var response = await SendAsync(
            HttpMethod.Put,
            $"api/products/{id}",
            request,
            ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response, ct);

        return await response.Content.ReadFromJsonAsync<
            ProductResponseViewModel>(
                JsonOptions, ct);
    }

    // -------------------------------------------------------
    // DELETE: api/products/{id}
    // API returns 204 NoContent on success.
    // -------------------------------------------------------
    public async Task<bool> DeactivateAsync(
        int id,
        CancellationToken ct = default)
    {
        using var response = await SendAsync(
            HttpMethod.Delete,
            $"api/products/{id}",
            null,
            ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        await EnsureSuccessAsync(response, ct);

        return true;
    }

    // -------------------------------------------------------
    // COMMON HTTP REQUEST
    // -------------------------------------------------------
    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        object? body,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url);

        // Forward bearer token only if the incoming MVC
        // request actually contains one.
        var bearer = _context.HttpContext?
            .Request.Headers.Authorization.ToString();

        if (AuthenticationHeaderValue.TryParse(
                bearer, out var authorization) &&
            string.Equals(
                authorization.Scheme,
                "Bearer",
                StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.Authorization = authorization;
        }

        // JSON request body
        if (body is not null)
        {
            request.Content = JsonContent.Create(
                body, options: JsonOptions);
        }

        // Correlation ID propagation
        var correlationId = _context.HttpContext?
            .Request.Headers["X-Correlation-ID"].ToString();

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            request.Headers.TryAddWithoutValidation(
                "X-Correlation-ID", correlationId);
        }
        Console.WriteLine("========== PRODUCT API DEBUG ==========");
        Console.WriteLine($"Base Address : {_http.BaseAddress}");
        Console.WriteLine($"Request URL  : {request.RequestUri}");
        Console.WriteLine($"Environment  : {Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}");
        Console.WriteLine("=======================================");

        return await _http.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            ct);
    }

    // -------------------------------------------------------
    // COMMON ERROR HANDLING
    // -------------------------------------------------------
    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var message = await response.Content
            .ReadAsStringAsync(ct);

        throw new ProductApiException(
            (int)response.StatusCode,
            string.IsNullOrWhiteSpace(message)
                ? response.ReasonPhrase ??
                  "Product API request failed."
                : message);
    }
}

// -----------------------------------------------------------
// API PAGED RESULT CONTRACT
// -----------------------------------------------------------
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

// -----------------------------------------------------------
// MVC PAGED RESULT
// -----------------------------------------------------------
public sealed class PagedResultViewModel
{
    public IReadOnlyList<ProductResponseViewModel> Items
    { get; set; } = [];

    public int Page { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }
}

// -----------------------------------------------------------
// PRODUCT DASHBOARD SUMMARY
// -----------------------------------------------------------
public sealed class ProductDashboardSummaryViewModel
{
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public int InactiveProducts { get; set; }

    public int RawMaterials { get; set; }
    public int PackagingMaterials { get; set; }
    public int Intermediates { get; set; }
    public int FinishedProducts { get; set; }

    public int ActivePharmaceuticalIngredients { get; set; }
}

// -----------------------------------------------------------
// API EXCEPTION
// -----------------------------------------------------------
public sealed class ProductApiException(
    int statusCode,
    string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
