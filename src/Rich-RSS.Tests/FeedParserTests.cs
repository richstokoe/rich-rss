using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for feed parsing and normalization (AC #2).
/// </summary>
public class FeedParserTests
{
    private readonly string _fixturePath = Path.Combine("Fixtures");

    [Fact]
    public void ParseValidRss2_ReturnsNormalizedArticles()
    {
        // Arrange
        var parser = new Rss2FeedParser();
        var xml = File.ReadAllText(Path.Combine(_fixturePath, "valid-rss2.xml"));

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(2);

        var first = result.Articles[0];
        first.Title.Should().Be("First Post");
        first.Link.Should().Be("https://example.com/blog/first-post");
        first.GUID.Should().Be("unique-id-1");
        first.PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public void ParseValidAtom_ReturnsNormalizedArticles()
    {
        // Arrange
        var parser = new AtomFeedParser();
        var xml = File.ReadAllText(Path.Combine(_fixturePath, "valid-atom.xml"));

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(2);

        var first = result.Articles[0];
        first.Title.Should().Be("First Post");
        first.Link.Should().Be("https://example.com/blog/first-post");
        first.GUID.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ParseMalformedXml_ReturnsFailure()
    {
        // Arrange
        var parser = new Rss2FeedParser();
        var xml = File.ReadAllText(Path.Combine(_fixturePath, "malformed.xml"));

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ParseNonFeedHtml_ReturnsFailure()
    {
        // Arrange
        var parser = new Rss2FeedParser();
        var html = File.ReadAllText(Path.Combine(_fixturePath, "not-a-feed.html"));

        // Act
        var result = parser.Parse(html);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ParseEmptyFeed_ReturnsSuccessWithNoArticles()
    {
        // Arrange
        var parser = new Rss2FeedParser();
        var xml = File.ReadAllText(Path.Combine(_fixturePath, "empty-feed.xml"));

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().BeEmpty();
    }

    [Theory]
    [InlineData("valid-rss2.xml", "valid-atom.xml")]
    public void Rss2AndAtom_ProduceEquivalentNormalizedOutput(string rssFile, string atomFile)
    {
        // Arrange
        var rssParser = new Rss2FeedParser();
        var atomParser = new AtomFeedParser();

        // Act
        var rssResult = rssParser.Parse(File.ReadAllText(Path.Combine(_fixturePath, rssFile)));
        var atomResult = atomParser.Parse(File.ReadAllText(Path.Combine(_fixturePath, atomFile)));

        // Assert — both should parse successfully with same article count
        rssResult.IsSuccess.Should().BeTrue();
        atomResult.IsSuccess.Should().BeTrue();
        rssResult.Articles.Count.Should().Be(atomResult.Articles.Count);
    }
}