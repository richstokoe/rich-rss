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

    [Fact]
    public void AtomParser_InvalidRootElement_ReturnsFailure()
    {
        // Arrange - RSS feed instead of Atom
        var parser = new AtomFeedParser();
        var xml = File.ReadAllText(Path.Combine(_fixturePath, "valid-rss2.xml"));

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Not a valid Atom feed");
    }

    [Fact]
    public void AtomParser_ParseError_ReturnsFailure()
    {
        // Arrange - malformed XML that will cause parse error
        var parser = new AtomFeedParser();
        var xml = "<invalid><unclosed>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Parse error");
    }

    [Fact]
    public void Rss2Parser_InvalidRootElement_ReturnsFailure()
    {
        // Arrange - Atom feed instead of RSS 2.0
        var parser = new Rss2FeedParser();
        var xml = File.ReadAllText(Path.Combine(_fixturePath, "valid-atom.xml"));

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Rss2Parser_MissingTitle_ReturnsArticleWithEmptyTitle()
    {
        // Arrange - RSS feed with item missing title
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"">
  <channel>
    <title>Test Feed</title>
    <item>
      <link>https://example.com/no-title</link>
      <description>No title here</description>
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(1);
        result.Articles[0].Title.Should().BeEmpty();
    }

    [Fact]
    public void Rss2Parser_MissingPubDate_ReturnsArticleWithNullPublishedAt()
    {
        // Arrange - RSS feed with item missing pubDate
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>No Date Item</title>
      <link>https://example.com/no-date</link>
      <description>No date here</description>
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(1);
        result.Articles[0].PublishedAt.Should().BeNull();
    }

    [Fact]
    public void AtomParser_MissingOptionalFields_ReturnsArticleWithDefaults()
    {
        // Arrange - Atom entry with minimal fields
        var parser = new AtomFeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<feed xmlns=""http://www.w3.org/2005/Atom"">
  <title>Test Feed</title>
  <entry>
    <id>tag:example.com,2024:minimal-entry</id>
  </entry>
</feed>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(1);
        result.Articles[0].Title.Should().BeEmpty();
        result.Articles[0].Link.Should().BeEmpty();
        result.Articles[0].PublishedAt.Should().BeNull();
    }

    [Fact]
    public void AtomParser_InvalidDate_ReturnsArticleWithNullPublishedAt()
    {
        // Arrange - Atom entry with invalid date
        var parser = new AtomFeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<feed xmlns=""http://www.w3.org/2005/Atom"">
  <title>Test Feed</title>
  <entry>
    <id>tag:example.com,2024:bad-date</id>
    <title>Bad Date Entry</title>
    <published>not-a-date</published>
  </entry>
</feed>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(1);
        result.Articles[0].PublishedAt.Should().BeNull();
    }

    [Fact]
    public void Rss2Parser_MissingVersionAttribute_ReturnsFailure()
    {
        // Arrange - RSS feed without version attribute
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss>
  <channel>
    <title>Test Feed</title>
    <item>
      <title>Test Item</title>
      <link>https://example.com/item</link>
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("RSS version attribute missing");
    }

    [Fact]
    public void Rss2Parser_NonRfc822Date_UsesFallbackParsing()
    {
        // Arrange - RSS feed with non-RFC822 date format (ISO 8601)
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>ISO Date Item</title>
      <link>https://example.com/item</link>
      <pubDate>2024-01-02T12:00:00Z</pubDate>
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(1);
        result.Articles[0].PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public void Rss2Parser_MediaContentImage_ExtractsThumbnailUrl()
    {
        // Arrange - RSS item with media:content medium="image" (RSS Media module)
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"" xmlns:media=""http://search.yahoo.com/mrss/"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>Image Item</title>
      <link>https://example.com/item</link>
      <media:content url=""https://example.com/thumb.jpg"" medium=""image"" />
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles.Should().HaveCount(1);
        result.Articles[0].ThumbnailUrl.Should().Be("https://example.com/thumb.jpg");
    }

    [Fact]
    public void Rss2Parser_MediaContentImageType_ExtractsThumbnailUrl()
    {
        // Arrange - media:content without medium but with image/* type
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"" xmlns:media=""http://search.yahoo.com/mrss/"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>Image Item</title>
      <link>https://example.com/item</link>
      <media:content url=""https://example.com/thumb.png"" type=""image/png"" />
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().Be("https://example.com/thumb.png");
    }

    [Fact]
    public void Rss2Parser_MediaImage_ExtractsThumbnailUrl()
    {
        // Arrange - RSS item with media:image shorthand
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"" xmlns:media=""http://search.yahoo.com/mrss/"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>Image Item</title>
      <link>https://example.com/item</link>
      <media:image url=""https://example.com/image.jpg"" />
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().Be("https://example.com/image.jpg");
    }

    [Fact]
    public void Rss2Parser_EnclosureImage_ExtractsThumbnailUrl()
    {
        // Arrange - RSS item with image enclosure (no media module)
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>Enclosure Item</title>
      <link>https://example.com/item</link>
      <enclosure url=""https://example.com/photo.jpg"" type=""image/jpeg"" length=""12345"" />
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().Be("https://example.com/photo.jpg");
    }

    [Fact]
    public void Rss2Parser_NoThumbnail_ThumbnailUrlIsNull()
    {
        // Arrange - RSS item with no image references at all
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>Plain Item</title>
      <link>https://example.com/item</link>
      <description>No images here</description>
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().BeNull();
    }

    [Fact]
    public void Rss2Parser_NonImageEnclosure_ThumbnailUrlIsNull()
    {
        // Arrange - enclosure with a non-image type (e.g. audio) must not be treated as thumbnail
        var parser = new Rss2FeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<rss version=""2.0"">
  <channel>
    <title>Test Feed</title>
    <item>
      <title>Audio Item</title>
      <link>https://example.com/item</link>
      <enclosure url=""https://example.com/episode.mp3"" type=""audio/mpeg"" length=""12345"" />
    </item>
  </channel>
</rss>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().BeNull();
    }

    [Fact]
    public void AtomParser_MediaContentImage_ExtractsThumbnailUrl()
    {
        // Arrange - Atom entry with media:content medium="image"
        var parser = new AtomFeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<feed xmlns=""http://www.w3.org/2005/Atom"" xmlns:media=""http://search.yahoo.com/mrss/"">
  <title>Test Feed</title>
  <entry>
    <id>tag:example.com,2024:image-entry</id>
    <title>Image Entry</title>
    <link href=""https://example.com/entry"" />
    <media:content url=""https://example.com/thumb.jpg"" medium=""image"" />
  </entry>
</feed>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().Be("https://example.com/thumb.jpg");
    }

    [Fact]
    public void AtomParser_EnclosureLinkImage_ExtractsThumbnailUrl()
    {
        // Arrange - Atom entry with link rel="enclosure" of image type
        var parser = new AtomFeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<feed xmlns=""http://www.w3.org/2005/Atom"">
  <title>Test Feed</title>
  <entry>
    <id>tag:example.com,2024:enclosure-entry</id>
    <title>Enclosure Entry</title>
    <link href=""https://example.com/entry"" />
    <link rel=""enclosure"" type=""image/jpeg"" href=""https://example.com/photo.jpg"" />
  </entry>
</feed>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().Be("https://example.com/photo.jpg");
    }

    [Fact]
    public void AtomParser_NoThumbnail_ThumbnailUrlIsNull()
    {
        // Arrange - Atom entry with no image references
        var parser = new AtomFeedParser();
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<feed xmlns=""http://www.w3.org/2005/Atom"">
  <title>Test Feed</title>
  <entry>
    <id>tag:example.com,2024:plain-entry</id>
    <title>Plain Entry</title>
    <link href=""https://example.com/entry"" />
  </entry>
</feed>";

        // Act
        var result = parser.Parse(xml);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Articles[0].ThumbnailUrl.Should().BeNull();
    }
}