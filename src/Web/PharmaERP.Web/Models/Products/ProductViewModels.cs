using System.ComponentModel.DataAnnotations;

namespace PharmaERP.Web.Models.Products;

public enum ProductType
{
    RawMaterial = 1,
    PackagingMaterial = 2,
    Intermediate = 3,
    FinishedProduct = 4,
    ActivePharmaceuticalIngredient = 5
}

public sealed class ProductQueryViewModel
{
    public string? Search { get; set; }
    public int? ProductCategoryId { get; set; }
    public ProductType? ProductType { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "ProductName";
    public string SortDirection { get; set; } = "asc";
}

public sealed class ProductFormViewModel
{
    public int ProductId { get; set; }

    [Required, StringLength(40, MinimumLength = 2)]
    [Display(Name = "Product code")]
    public string ProductCode { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 2)]
    [Display(Name = "Product name")]
    public string ProductName { get; set; } = "";

    [StringLength(200)]
    public string? GenericName { get; set; }

    [StringLength(150)]
    public string? BrandName { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Category")]
    public int ProductCategoryId { get; set; }

    public ProductType ProductType { get; set; }

    [StringLength(80)]
    public string? DosageForm { get; set; }

    [StringLength(80)]
    public string? Strength { get; set; }

    [Required, StringLength(30)]
    public string UnitOfMeasure { get; set; } = "EA";

    [StringLength(200)]
    public string? Manufacturer { get; set; }

    [StringLength(200)]
    public string? StorageCondition { get; set; }

    [StringLength(20)]
    public string? HSNCode { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal? GstPercent { get; set; }

    [StringLength(80)]
    public string? Barcode { get; set; }

    public bool IsPrescriptionRequired { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ProductCategoryViewModel
{
    public int ProductCategoryId { get; set; }
    public string CategoryCode { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int ProductCount { get; set; }
}

public sealed class ProductResponseViewModel
{
    public int ProductId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string? GenericName { get; set; }
    public string? BrandName { get; set; }
    public int ProductCategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public ProductType ProductType { get; set; }
    public string? DosageForm { get; set; }
    public string? Strength { get; set; }
    public string UnitOfMeasure { get; set; } = "";
    public string? Manufacturer { get; set; }
    public string? StorageCondition { get; set; }
    public string? HSNCode { get; set; }
    public decimal? GstPercent { get; set; }
    public string? Barcode { get; set; }
    public bool IsPrescriptionRequired { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime? ModifiedOn { get; set; }
}

public sealed class PagedProductsViewModel
{
    public IReadOnlyList<ProductResponseViewModel> Items { get; set; } = [];
    public ProductQueryViewModel Query { get; set; } = new();
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int ActiveCount { get; set; }
    public int InactiveCount { get; set; }
    public IReadOnlyList<ProductCategoryViewModel> Categories { get; set; } = [];
}
