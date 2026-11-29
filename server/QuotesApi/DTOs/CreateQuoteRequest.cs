// server/QuotesApi/DTOs/CreateQuoteRequest.cs
using System.ComponentModel.DataAnnotations;

namespace QuotesApi.DTOs;

public class CreateQuoteRequest
{
    [Required, MinLength(3), MaxLength(1000)]
    public string Content { get; set; } = string.Empty;

    [Required, MinLength(2), MaxLength(120)]
    public string Author { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string CategorySlug { get; set; } = "wisdom";
}