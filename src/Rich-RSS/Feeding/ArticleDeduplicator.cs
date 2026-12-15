namespace Rich_RSS.Feeding;

/// <summary>
/// Filters duplicate articles based on GUID or link+date fallback.
/// </summary>
public class ArticleDeduplicator
{
    public List<Article> FilterDuplicates(List<Article> incoming, List<Article> existing)
    {
        var existingKeys = new HashSet<string>();

        foreach (var article in existing)
        {
            existingKeys.Add(GetKey(article));
        }

        return incoming.Where(a => !existingKeys.Contains(GetKey(a))).ToList();
    }

    private static string GetKey(Article article)
    {
        // Prefer GUID if present
        if (!string.IsNullOrWhiteSpace(article.GUID))
            return $"guid:{article.GUID}";

        // Fallback to link + published date
        var link = article.Link ?? string.Empty;
        var date = article.PublishedAt?.ToString("yyyyMMddHHmmss") ?? string.Empty;
        return $"linkdate:{link}|{date}";
    }
}