using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmaERP.Web.Models.Products;
using PharmaERP.Web.Services;

namespace PharmaERP.Web.Controllers;

[Route("products")]
public sealed class ProductsController : Controller
{
    private readonly ProductApiClient _api;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(ProductApiClient api, ILogger<ProductsController> logger)
    {
        _api = api;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(ProductQueryViewModel query, CancellationToken ct)
    {
        try
        {
            var result = await _api.SearchAsync(query, ct);
            var categories = await _api.CategoriesAsync(ct);
            var model = new PagedProductsViewModel
            {
                Items = result.Items,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages,
                Query = query,
                Categories = categories,
                ActiveCount = result.Items.Count(x => x.IsActive),
                InactiveCount = result.Items.Count(x => !x.IsActive)
            };
            return View(model);
        }
        catch (ProductApiException ex)
        {
            _logger.LogWarning(ex, "Product API returned {StatusCode}", ex.StatusCode);
            ViewBag.ApiError = ex.StatusCode == 401 || ex.StatusCode == 403
                ? "Product API authorization failed. Sign in with a ProductAdmin or ExecutiveAdmin role."
                : "Product service is temporarily unavailable.";
            return View(new PagedProductsViewModel { Query = query });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to reach Product API through Gateway.");
            ViewBag.ApiError = "Cannot connect to Product Service. Check Gateway and Product API availability.";
            return View(new PagedProductsViewModel { Query = query });
        }
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        await LoadCategories(ct);
        return View(new ProductFormViewModel());
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            await LoadCategories(ct);
            return View(model);
        }

        try
        {
            await _api.CreateAsync(model, ct);
            TempData["Success"] = "Product created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (ProductApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadCategories(ct);
            return View(model);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var product = await _api.GetAsync(id, ct);
        return product is null ? NotFound() : View(product);
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var p = await _api.GetAsync(id, ct);
        if (p is null) return NotFound();
        await LoadCategories(ct);
        return View(new ProductFormViewModel
        {
            ProductId = p.ProductId, ProductCode = p.ProductCode, ProductName = p.ProductName,
            GenericName = p.GenericName, BrandName = p.BrandName, ProductCategoryId = p.ProductCategoryId,
            ProductType = p.ProductType, DosageForm = p.DosageForm, Strength = p.Strength,
            UnitOfMeasure = p.UnitOfMeasure, Manufacturer = p.Manufacturer,
            StorageCondition = p.StorageCondition, HSNCode = p.HSNCode, GstPercent = p.GstPercent,
            Barcode = p.Barcode, IsPrescriptionRequired = p.IsPrescriptionRequired, IsActive = p.IsActive
        });
    }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            await LoadCategories(ct);
            return View(model);
        }

        try
        {
            var updated = await _api.UpdateAsync(id, model, ct);
            if (updated is null) return NotFound();
            TempData["Success"] = "Product updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ProductApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadCategories(ct);
            return View(model);
        }
    }

    [HttpPost("{id:int}/deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
    {
        try
        {
            if (!await _api.DeactivateAsync(id, ct)) return NotFound();
            TempData["Success"] = "Product deactivated. It remains in the audit history.";
        }
        catch (ProductApiException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategories(CancellationToken ct)
    {
        var categories = await _api.CategoriesAsync(ct);
        ViewBag.Categories = new SelectList(categories, "ProductCategoryId", "CategoryName");
    }
}
