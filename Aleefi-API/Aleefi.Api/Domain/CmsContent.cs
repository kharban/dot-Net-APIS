using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>Bilingual static CMS page content (About/Privacy/Terms, customer and sitter variants).</summary>
public class CmsContent
{
    public int Id { get; set; }

    public CmsPageType PageType { get; set; }

    [Required, MaxLength(200)]
    public string TitleEn { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string TitleAr { get; set; } = string.Empty;

    [Required]
    public string BodyEn { get; set; } = string.Empty;

    [Required]
    public string BodyAr { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A bilingual FAQ entry, optionally scoped to customers or sitters.</summary>
public class Faq
{
    public int Id { get; set; }

    [Required, MaxLength(300)]
    public string QuestionEn { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string QuestionAr { get; set; } = string.Empty;

    [Required]
    public string AnswerEn { get; set; } = string.Empty;

    [Required]
    public string AnswerAr { get; set; } = string.Empty;

    /// <summary>null = shown to everyone; otherwise scoped to one audience.</summary>
    public UserRole? Audience { get; set; }

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
