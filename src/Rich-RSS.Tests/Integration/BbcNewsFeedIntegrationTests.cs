using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests.Integration;

/// <summary>
/// Real end-to-end integration tests against the BBC Top News feed.
/// These hit the network; tagged Integration so they can be filtered when offline.
/// </summary>
[Trait("Category", "Integration")]
public class BbcNewsFeedIntegrationTests
{
    private const string BbcTopNewsUrl = "https://feeds.bbci.co.uk/news/rss.xml";

    [Fact]
    public async Task FetchAndParse_BbcTopNews_ReturnsNormalizedArticles()
    {
        var fetcher = new FeedFetcher(new RealHttpClientFactory());

        var fetch = await fetcher.FetchAsync(BbcTopNewsUrl);

        fetch.IsSuccess.Should().BeTrue(fetch.ErrorMessage ?? "BBC feed fetch failed");
        fetch.NotModified.Should().BeFalse("a first fetch should return content, not a 304");
        fetch.Content.Should().NotBeNullOrWhiteSpace();

        var parse = new Rss2FeedParser().Parse(fetch.Content!);

        parse.IsSuccess.Should().BeTrue(parse.ErrorMessage ?? "BBC feed parse failed");
        parse.Articles.Count.Should().BeGreaterThanOrEqualTo(5, "the BBC Top News feed carries dozens of items");

        foreach (var article in parse.Articles)
        {
            article.Title.Should().NotBeNullOrWhiteSpace("every BBC item has a title");
            article.Link.Should().StartWith("https://", "BBC links are absolute https URLs");
            article.PublishedAt.Should().NotBeNull("BBC items carry pubDate");
        }
    }

    [Fact]
    public async Task IngestTwice_DoesNotCreateDuplicateArticles()
    {
        var parser = new Rss2FeedParser();
        var deduplicator = new ArticleDeduplicator();
        var store = new InMemoryArticleStore();

        // First pass: fetch, parse, store.
        var firstFetch = await new FeedFetcher(new RealHttpClientFactory()).FetchAsync(BbcTopNewsUrl);
        firstFetch.IsSuccess.Should().BeTrue(firstFetch.ErrorMessage ?? "first BBC fetch failed");
        var firstParse = parser.Parse(firstFetch.Content!);
        firstParse.IsSuccess.Should().BeTrue();
        foreach (var article in firstParse.Articles) store.Add(article);

        // Second pass: same feed again — dedupe must reject every item.
        var secondFetch = await new FeedFetcher(new RealHttpClientFactory()).FetchAsync(BbcTopNewsUrl);
        secondFetch.IsSuccess.Should().BeTrue(secondFetch.ErrorMessage ?? "second BBC fetch failed");
        var secondParse = parser.Parse(secondFetch.Content!);
        secondParse.IsSuccess.Should().BeTrue();

        var existing = store.GetArticles(FeedRegistration.DefaultTenantId);
        var fresh = deduplicator.FilterDuplicates(secondParse.Articles, existing);

        fresh.Should().BeEmpty("re-ingesting the same feed must not add duplicates");
        store.GetArticles(FeedRegistration.DefaultTenantId).Count.Should().Be(existing.Count);
    }

    private sealed class RealHttpClientFactory : IFetcherHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new HttpClient();
    }
}