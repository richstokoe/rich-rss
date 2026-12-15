using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for de-duplication logic (AC #3).
/// </summary>
public class FeedDeduplicationTests
{
    [Fact]
    public void DuplicateGuid_IsDetected()
    {
        // Arrange
        var existing = new List<Article>
        {
            new Article { GUID = "unique-1", Title = "Post 1" },
            new Article { GUID = "unique-2", Title = "Post 2" }
        };
        var incoming = new List<Article>
        {
            new Article { GUID = "unique-1", Title = "Post 1 (updated)" },
            new Article { GUID = "unique-3", Title = "Post 3" }
        };

        // Act
        var deduper = new ArticleDeduplicator();
        var result = deduper.FilterDuplicates(incoming, existing);

        // Assert
        result.Should().HaveCount(1);
        result[0].GUID.Should().Be("unique-3");
    }

    [Fact]
    public void NoGuid_FallsBackToLinkAndDate()
    {
        // Arrange
        var existing = new List<Article>
        {
            new Article { GUID = null, Link = "https://example.com/post", PublishedAt = DateTime.UtcNow.AddDays(-1) }
        };
        var incoming = new List<Article>
        {
            new Article { GUID = null, Link = "https://example.com/post", PublishedAt = DateTime.UtcNow.AddDays(-1) },
            new Article { GUID = null, Link = "https://example.com/other", PublishedAt = DateTime.UtcNow }
        };

        // Act
        var deduper = new ArticleDeduplicator();
        var result = deduper.FilterDuplicates(incoming, existing);

        // Assert — only the new one passes
        result.Should().HaveCount(1);
        result[0].Link.Should().Be("https://example.com/other");
    }

    [Fact]
    public void EmptyExistingList_AllIncomingPass()
    {
        // Arrange
        var existing = new List<Article>();
        var incoming = new List<Article>
        {
            new Article { GUID = "a" },
            new Article { GUID = "b" }
        };

        // Act
        var deduper = new ArticleDeduplicator();
        var result = deduper.FilterDuplicates(incoming, existing);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public void EmptyIncomingList_ReturnsEmpty()
    {
        // Arrange
        var existing = new List<Article> { new Article { GUID = "a" } };
        var incoming = new List<Article>();

        // Act
        var deduper = new ArticleDeduplicator();
        var result = deduper.FilterDuplicates(incoming, existing);

        // Assert
        result.Should().BeEmpty();
    }
}