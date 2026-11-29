using System.ComponentModel.DataAnnotations;

namespace QuotesApi.Models;

public class Quote
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(1000)]
    public string Content { get; set; } = string.Empty;

    public int AuthorId { get; set; }
    public Author Author { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public bool IsFavorite { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}