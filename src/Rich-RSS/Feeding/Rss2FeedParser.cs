using System.Xml.Linq;

namespace Rich_RSS.Feeding;

/// <summary>
/// Parses RSS 2.0 feeds into normalized articles.
/// </summary>
public class Rss2FeedParser : IFeedParser
{
    public ParseResult Parse(string xmlContent)
    {
        try
        {
            var doc = XDocument.Parse(xmlContent);
            var rss = doc.Root;

            if (rss?.Name != "rss")
                return new ParseResult { IsSuccess = false, ErrorMessage = "Not a valid RSS feed" };

            var version = rss.Attribute("version")?.Value;
            if (string.IsNullOrEmpty(version))
                return new ParseResult { IsSuccess = false, ErrorMessage = "RSS version attribute missing" };

            var channel = rss.Element("channel");
            if (channel == null)
                return new ParseResult { IsSuccess = false, ErrorMessage = "Channel element missing" };

            var articles = new List<Article>();
            foreach (var item in channel.Elements("item"))
            {
                // Handle content:encoded which has a namespace prefix
                var contentEncoded = item.Elements().FirstOrDefault(e => 
                    e.Name.LocalName == "encoded" && 
                    e.Name.Namespace != XNamespace.None);
                
                var article = new Article
                {
                    Title = item.Element("title")?.Value ?? string.Empty,
                    Link = item.Element("link")?.Value ?? string.Empty,
                    GUID = item.Element("guid")?.Value,
                    PublishedAt = ParseDate(item.Element("pubDate")?.Value),
                    Author = item.Element("author")?.Value,
                    Summary = item.Element("description")?.Value,
                    Content = contentEncoded?.Value ?? item.Element("description")?.Value,
                    ThumbnailUrl = ExtractThumbnail(item)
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

    /// <summary>
    /// Extracts a thumbnail URL from an RSS item. Checks media:content and
    /// media:image (RSS Media module), then enclosure with an image type.
    /// </summary>
    private static string? ExtractThumbnail(XElement item)
    {
        var media = XNamespace.Get("http://search.yahoo.com/mrss/");

        // media:content declared as an image (medium="image" or image/* type)
        var content = item.Elements(media + "content").FirstOrDefault(e =>
            e.Attribute("medium")?.Value == "image" ||
            IsImageType(e.Attribute("type")?.Value));
        if (content != null)
            return content.Attribute("url")?.Value;

        // media:image shorthand
        var image = item.Element(media + "image");
        if (image != null)
            return image.Attribute("url")?.Value;

        // enclosure with an image type
        var enclosure = item.Elements("enclosure").FirstOrDefault(e => IsImageType(e.Attribute("type")?.Value));
        return enclosure?.Attribute("url")?.Value;
    }

    private static bool IsImageType(string? type) =>
        !string.IsNullOrEmpty(type) && type.StartsWith("image/", StringComparison.OrdinalIgnoreCase);

    private static DateTime? ParseDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr)) return null;
        
        // Try RFC 822 format (RSS 2.0 standard)
        if (DateTime.TryParseExact(dateStr, 
            "ddd, dd MMM yyyy HH:mm:ss GMT", 
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, 
            out var result))
            return result;

        // Fallback to general parsing
        return DateTime.TryParse(dateStr, out result) ? result : null;
    }
}