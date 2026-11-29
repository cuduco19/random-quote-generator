using Microsoft.EntityFrameworkCore;
using QuotesApi.Models;

namespace QuotesApi.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(QuotesDbContext db)
    {
        if (await db.Categories.AnyAsync()) return;

        var programming = new Category { Name = "Programming", Slug = "programming" };
        var wisdom = new Category { Name = "Wisdom", Slug = "wisdom" };
        var leadership = new Category { Name = "Leadership", Slug = "leadership" };
        var mindset = new Category { Name = "Mindset", Slug = "mindset" };

        db.Categories.AddRange(programming, wisdom, leadership, mindset);
        await db.SaveChangesAsync();

        var seedData = new (string Content, string Author, Category Category, bool IsFavorite)[]
        {
            ("Simplicity is the soul of efficiency.", "Austin Freeman", programming, true),
            ("Code is like humor. When you have to explain it, it's bad.", "Cory House", programming, false),
            ("First, solve the problem. Then, write the code.", "John Johnson", programming, true),
            ("Make it work, make it right, make it fast.", "Kent Beck", programming, false),
            ("Programs must be written for people to read, and only incidentally for machines to execute.", "Harold Abelson", programming, false),
            ("Simplicity is the ultimate sophistication.", "Leonardo da Vinci", wisdom, true),
            ("The only true wisdom is in knowing you know nothing.", "Socrates", wisdom, false),
            ("Knowing yourself is the beginning of all wisdom.", "Aristotle", wisdom, false),
            ("Before you are a leader, success is all about growing yourself. When you become a leader, success is all about growing others.", "Jack Welch", leadership, false),
            ("Management is doing things right; leadership is doing the right things.", "Peter Drucker", leadership, true),
            ("Whether you think you can or you think you can't, you're right.", "Henry Ford", mindset, false),
            ("The impediment to action advances action. What stands in the way becomes the way.", "Marcus Aurelius", mindset, true),
        };

        var authorCache = new Dictionary<string, Author>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in seedData)
        {
            if (!authorCache.TryGetValue(item.Author, out var author))
            {
                author = new Author { Name = item.Author };
                db.Authors.Add(author);
                authorCache[item.Author] = author;
            }

            db.Quotes.Add(new Quote
            {
                Content = item.Content,
                Author = author,
                Category = item.Category,
                IsFavorite = item.IsFavorite,
            });
        }

        await db.SaveChangesAsync();
    }
}