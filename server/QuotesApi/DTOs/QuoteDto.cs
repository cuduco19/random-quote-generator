// server/QuotesApi/DTOs/QuoteDto.cs
namespace QuotesApi.DTOs;

public record QuoteDto(
    Guid Id,
    string Content,
    string Author,
    string Category,
    string CategorySlug,
    bool IsFavorite,
    DateTime CreatedAt
);

public record CategoryDto(
    int Id,
    string Name,
    string Slug,
    int QuoteCount
);

public record PagedQuotesResponse(
    IReadOnlyList<QuoteDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);