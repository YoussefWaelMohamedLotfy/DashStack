using System.ComponentModel.DataAnnotations;

namespace DashStack.Blazor.Features.Products.Models;

public sealed record PromoBannerSlide(
    string DateRange,
    string Heading,
    string Subtitle,
    string ActionLabel,
    string AccentIconClass,
    string ThemeVariant);

public sealed record ProductImageSlide(
    string Label,
    string IconClass,
    string AccentTone);

public sealed record ProductItem(
    string Id,
    string Name,
    string Category,
    decimal Price,
    int Rating,
    int ReviewCount,
    bool IsFavorite,
    IReadOnlyList<ProductImageSlide> Images);

public sealed class ProductEditModel : IValidatableObject
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Product name must be between 2 and 80 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category is required.")]
    [StringLength(40, ErrorMessage = "Category must be 40 characters or fewer.")]
    public string Category { get; set; } = string.Empty;

    [Range(
        typeof(decimal),
        "0.01",
        "999999.99",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "Price must be between $0.01 and $999,999.99.")]
    public decimal Price { get; set; }

    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int Rating { get; set; } = 4;

    [Range(0, 1000000, ErrorMessage = "Review count must be between 0 and 1,000,000.")]
    public int ReviewCount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Name) && Name.Trim().Length is < 2 or > 80)
        {
            yield return new ValidationResult(
                "Product name must be between 2 and 80 characters.",
                [nameof(Name)]);
        }

        if (!string.IsNullOrWhiteSpace(Category) && Category.Trim().Length > 40)
        {
            yield return new ValidationResult(
                "Category must be 40 characters or fewer.",
                [nameof(Category)]);
        }
    }

    public static ProductEditModel FromProduct(ProductItem product)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new ProductEditModel
        {
            Id = product.Id,
            Name = product.Name,
            Category = product.Category,
            Price = product.Price,
            Rating = product.Rating,
            ReviewCount = product.ReviewCount,
        };
    }
}

public sealed record ProductsSnapshot(
    IReadOnlyList<PromoBannerSlide> PromoSlides,
    IReadOnlyList<ProductItem> Products);
