using System.Xml.Linq;

namespace Rich_RSS.Feeding;

/// <summary>
/// Parses Atom feeds into normalized articles.
/// </summary>
public class AtomFeedParser : IFeedParser
{
    private static readonly XNamespace AtomNs = "http://www.w3.org/2005/Atom";

    public ParseResult Parse(string xmlContent)
    {
        try
        {
            var doc = XDocument.Parse(xmlContent);
            var feed = doc.Root;

            if (feed?.Name != AtomNs + "feed")
                return new ParseResult { IsSuccess = false, ErrorMessage = "Not a valid Atom feed" };

            var articles = new List<Article>();
            foreach (var entry in feed.Elements(AtomNs + "entry"))
            {
                var article = new Article
                {
                    Title = entry.Element(AtomNs + "title")?.Value ?? string.Empty,
                    Link = entry.Element(AtomNs + "link")?.Attribute("href")?.Value ?? string.Empty,
                    GUID = entry.Element(AtomNs + "id")?.Value,
                    PublishedAt = ParseDate(entry.Element(AtomNs + "published")?.Value ?? entry.Element(AtomNs + "updated")?.Value),
                    Author = entry.Element(AtomNs + "author")?.Element("name")?.Value,
                    Summary = entry.Element(AtomNs + "summary")?.Value,
                    Content = entry.Element(AtomNs + "content")?.Value ?? entry.Element(AtomNs + "summary")?.Value
                };
                articles.Add(article);
            }

            return new ParseResult { IsSuccess = true, Articles = articles };
        }
        catch (Exception ex)
        {
            return new ParseResult { IsSuccess = false, ErrorMessage = $"Parse error: {ex.Message}" };
        }
    }

    private static DateTime? ParseDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr)) return null;
        return DateTime.TryParse(dateStr, out var result) ? result : null;
    }
}