namespace Rich_RSS.Feeding;

/// <summary>
/// Result of parsing a feed document.
/// </summary>
public class ParseResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public List<Article> Articles { get; set; } = new();
}

/// <summary>
/// Interface for feed parsers (RSS 2.0, Atom, etc.).
/// </summary>
public interface IFeedParser
{
    ParseResult Parse(string xmlContent);
}