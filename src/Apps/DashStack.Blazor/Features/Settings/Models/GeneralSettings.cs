using System.ComponentModel.DataAnnotations;

namespace DashStack.Blazor.Features.Settings.Models;

public sealed record GeneralSettings(
    string SiteName,
    string Copyright,
    string SeoTitle,
    string SeoDescription,
    string SeoKeywords,
    string? LogoFileName = null,
    string? LogoPreviewSource = null,
    bool PreferDarkMode = false);

public sealed class GeneralSettingsFormModel
{
    [Required(ErrorMessage = "Site name is required.")]
    [StringLength(100, ErrorMessage = "Site name must be 100 characters or fewer.")]
    public string SiteName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Copyright text is required.")]
    [StringLength(150, ErrorMessage = "Copyright text must be 150 characters or fewer.")]
    public string Copyright { get; set; } = string.Empty;

    [Required(ErrorMessage = "SEO title is required.")]
    [StringLength(120, ErrorMessage = "SEO title must be 120 characters or fewer.")]
    public string SeoTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "SEO description is required.")]
    [StringLength(500, ErrorMessage = "SEO description must be 500 characters or fewer.")]
    public string SeoDescription { get; set; } = string.Empty;

    [Required(ErrorMessage = "SEO keywords are required.")]
    [StringLength(300, ErrorMessage = "SEO keywords must be 300 characters or fewer.")]
    public string SeoKeywords { get; set; } = string.Empty;

    public string? LogoFileName { get; set; }

    public string? LogoPreviewSource { get; set; }

    public bool PreferDarkMode { get; set; }

    public static GeneralSettingsFormModel FromSettings(GeneralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new GeneralSettingsFormModel
        {
            SiteName = settings.SiteName,
            Copyright = settings.Copyright,
            SeoTitle = settings.SeoTitle,
            SeoDescription = settings.SeoDescription,
            SeoKeywords = settings.SeoKeywords,
            LogoFileName = settings.LogoFileName,
            LogoPreviewSource = settings.LogoPreviewSource,
            PreferDarkMode = settings.PreferDarkMode,
        };
    }

    public GeneralSettings ToSettings() =>
        new(
            SiteName: SiteName.Trim(),
            Copyright: Copyright.Trim(),
            SeoTitle: SeoTitle.Trim(),
            SeoDescription: SeoDescription.Trim(),
            SeoKeywords: SeoKeywords.Trim(),
            LogoFileName: LogoFileName,
            LogoPreviewSource: LogoPreviewSource,
            PreferDarkMode: PreferDarkMode);
}
