using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Rich_RSS.Feeding;

namespace Rich_RSS.Endpoints;

/// <summary>
/// Minimal API endpoints for feed management and article retrieval.
/// </summary>
public static class FeedEndpoints
{
    public static void MapFeedEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/feeds");

        // POST /api/feeds — register a new feed
        group.MapPost("/", async ([FromBody] RegisterFeedRequest request, FeedIngestionService ingestionService) =>
        {
            if (string.IsNullOrWhiteSpace(request.Url))
                return Results.BadRequest(new { error = "URL is required." });

            var result = await ingestionService.RegisterAsync(request.Url);

            if (!result.IsSuccess)
                return Results.BadRequest(new { error = result.ErrorMessage });

            return Results.Ok(new
            {
                feedId = result.Feed!.Id,
                url = result.Feed.Url,
                tenantId = result.Feed.TenantId,
                createdAt = result.Feed.CreatedAt
            });
        })
        .WithName("RegisterFeed")
        .WithSummary("Register a new RSS/Atom feed");

        // GET /api/feeds — list all feeds with status
        group.MapGet("/", (IFeedStore feedStore, FeedStatusTracker statusTracker) =>
        {
            var feeds = feedStore.GetFeeds(FeedRegistration.DefaultTenantId);
            var feedDtos = feeds.Select(feed =>
            {
                var status = statusTracker.GetStatus(feed.Id);
                return new
                {
                    id = feed.Id,
                    url = feed.Url,
                    tenantId = feed.TenantId,
                    createdAt = feed.CreatedAt,
                    isHealthy = status?.IsHealthy ?? true,
                    lastError = status?.LastError,
                    lastFailureAt = status?.LastFailureAt
                };
            }).ToList();

            return Results.Ok(feedDtos);
        })
        .WithName("ListFeeds")
        .WithSummary("List all registered feeds with their health status");

        // DELETE /api/feeds/{id} — remove a feed
        group.MapDelete("/{id}", (string id, IFeedStore feedStore) =>
        {
            var removed = feedStore.Remove(id);
            return removed ? Results.NoContent() : Results.NotFound();
        })
        .WithName("RemoveFeed")
        .WithSummary("Remove a registered feed");

        // POST /api/feeds/{id}/refresh — manually refresh a feed
        group.MapPost("/{id}/refresh", async (string id, FeedIngestionService ingestionService, IFeedStore feedStore) =>
        {
            var feeds = feedStore.GetFeeds(FeedRegistration.DefaultTenantId);
            var feed = feeds.FirstOrDefault(f => f.Id == id);

            if (feed is null)
                return Results.NotFound();

            var outcome = await ingestionService.RefreshAsync(feed);

            if (!outcome.IsSuccess)
                return Results.BadRequest(new { error = outcome.ErrorMessage });

            return Results.Ok(new
            {
                newArticlesSaved = outcome.NewArticlesSaved,
                notModified = outcome.NotModified
            });
        })
        .WithName("RefreshFeed")
        .WithSummary("Manually refresh a feed and store any new articles");

        // GET /api/articles — list articles for the default tenant
        app.MapGet("/api/articles", (IArticleStore articleStore) =>
        {
            var articles = articleStore.GetArticles(FeedRegistration.DefaultTenantId);
            var articleDtos = articles.Select(article => new
            {
                id = article.Id,
                guid = article.GUID,
                title = article.Title,
                link = article.Link,
                publishedAt = article.PublishedAt,
                author = article.Author,
                summary = article.Summary,
                content = article.Content,
                thumbnailUrl = article.ThumbnailUrl,
                feedId = article.FeedId,
                tenantId = article.TenantId
            }).OrderByDescending(a => a.publishedAt).ToList();

            return Results.Ok(articleDtos);
        })
        .WithName("ListArticles")
        .WithSummary("List all articles for the default tenant");
    }
}

/// <summary>
/// Request body for registering a new feed.
/// </summary>
public record RegisterFeedRequest(string Url);