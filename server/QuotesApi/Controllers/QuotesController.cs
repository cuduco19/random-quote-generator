using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
using QuotesApi.DTOs;
using QuotesApi.Models;

namespace QuotesApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QuotesController : ControllerBase
{
    private readonly QuotesDbContext _db;

    public QuotesController(QuotesDbContext db) => _db = db;

    [HttpGet("random")]
    public async Task<ActionResult<QuoteDto>> GetRandomQuote(
        [FromQuery] string? category,
        CancellationToken ct)
    {
        var query = _db.Quotes
            .AsNoTracking()
            .Include(q => q.Author)
            .Include(q => q.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedSlug = category.Trim().ToLowerInvariant();
            query = query.Where(q => q.Category.Slug == normalizedSlug);
        }

        var count = await query.CountAsync(ct);
        if (count == 0)
        {
            return NotFound(new { message = "No quotes found for the requested category." });
        }

        var skip = Random.Shared.Next(0, count);
        var quote = await query
            .OrderBy(q => q.Id)
            .Skip(skip)
            .FirstAsync(ct);

        return Ok(ToDto(quote));
    }

    [HttpGet]
    public async Task<ActionResult<PagedQuotesResponse>> GetQuotes(
        [FromQuery] string? category,
        [FromQuery] string? search,
        [FromQuery] bool favoritesOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.Quotes
            .AsNoTracking()
            .Include(q => q.Author)
            .Include(q => q.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedSlug = category.Trim().ToLowerInvariant();
            query = query.Where(q => q.Category.Slug == normalizedSlug);
        }

        if (favoritesOnly)
        {
            query = query.Where(q => q.IsFavorite);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(q =>
                q.Content.ToLower().Contains(term) ||
                q.Author.Name.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(q => new QuoteDto(
                q.Id,
                q.Content,
                q.Author.Name,
                q.Category.Name,
                q.Category.Slug,
                q.IsFavorite,
                q.CreatedAt))
            .ToListAsync(ct);

        return Ok(new PagedQuotesResponse(items, totalCount, page, pageSize, totalPages));
    }

    [HttpPost]
    public async Task<ActionResult<QuoteDto>> CreateQuote(
        [FromBody] CreateQuoteRequest request,
        CancellationToken ct)
    {
        var cleanContent = request.Content.Trim();
        var cleanAuthor = request.Author.Trim();
        var normalizedSlug = request.CategorySlug.Trim().ToLowerInvariant();

        var category = await _db.Categories
            .FirstOrDefaultAsync(c => c.Slug == normalizedSlug, ct);

        if (category is null)
        {
            return BadRequest(new { message = $"Unknown category '{request.CategorySlug}'." });
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var author = await _db.Authors
            .FirstOrDefaultAsync(a => a.Name.ToLower() == cleanAuthor.ToLower(), ct);

        if (author is null)
        {
            author = new Author { Name = cleanAuthor };
            _db.Authors.Add(author);
            await _db.SaveChangesAsync(ct);
        }

        var quote = new Quote
        {
            Content = cleanContent,
            AuthorId = author.Id,
            CategoryId = category.Id,
            IsFavorite = false,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        quote.Author = author;
        quote.Category = category;

        return CreatedAtAction(nameof(GetQuotes), new { id = quote.Id }, ToDto(quote));
    }

    [HttpPatch("{id:guid}/favorite")]
    public async Task<ActionResult<QuoteDto>> ToggleFavorite(Guid id, CancellationToken ct)
    {
        var quote = await _db.Quotes
            .Include(q => q.Author)
            .Include(q => q.Category)
            .FirstOrDefaultAsync(q => q.Id == id, ct);

        if (quote is null) return NotFound();

        quote.IsFavorite = !quote.IsFavorite;
        await _db.SaveChangesAsync(ct);

        return Ok(ToDto(quote));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteQuote(Guid id, CancellationToken ct)
    {
        var quote = await _db.Quotes.FirstOrDefaultAsync(q => q.Id == id, ct);
        if (quote is null) return NotFound();

        _db.Quotes.Remove(quote);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private static QuoteDto ToDto(Quote q) => new(
        q.Id,
        q.Content,
        q.Author.Name,
        q.Category.Name,
        q.Category.Slug,
        q.IsFavorite,
        q.CreatedAt
    );
}