import { useState, useEffect } from "react";
import { ScrollArea } from "@/components/ui/scroll-area";

interface Article {
  id: string;
  guid?: string;
  title: string;
  link: string;
  publishedAt?: string;
  author?: string;
  summary?: string;
  content?: string;
  thumbnailUrl?: string;
  feedId: string;
  tenantId: string;
}

export function FeedsPage() {
  const [articles, setArticles] = useState<Article[]>([]);
  const [error, setError] = useState<string | null>(null);

  const loadArticles = async () => {
    try {
      const response = await fetch("/api/articles");
      if (!response.ok) throw new Error("Failed to load articles");
      const data = await response.json();
      setArticles(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unknown error");
    }
  };

  useEffect(() => {
    loadArticles();

    // Auto-refresh articles every 5 minutes to match polling interval
    const interval = setInterval(
      () => {
        loadArticles();
      },
      5 * 60 * 1000,
    ); // 5 minutes

    return () => clearInterval(interval);
  }, []);

  return (
    <div className="flex h-screen flex-col">
      <div className="border-b p-4">
        <h1 className="text-2xl font-bold">Feeds</h1>
        <p className="text-sm text-muted-foreground">
          {articles.length} article{articles.length === 1 ? "" : "s"} from your
          feeds
        </p>
      </div>

      <ScrollArea className="flex-1">
        <div className="container mx-auto p-4 space-y-4">
          {error && (
            <p className="rounded-lg border border-destructive/50 bg-destructive/10 p-3 text-sm text-destructive">
              {error}
            </p>
          )}

          {articles.length === 0 ? (
            <div className="flex h-full items-center justify-center py-24 text-muted-foreground">
              No articles yet. Add a feed in Settings to see content here.
            </div>
          ) : (
            articles.map((article) => (
              <div key={article.id} className="rounded-lg border p-4">
                <div className="flex items-start gap-4">
                  {article.thumbnailUrl && (
                    <img
                      src={article.thumbnailUrl}
                      alt=""
                      loading="lazy"
                      className="size-28 shrink-0 rounded-md object-cover"
                    />
                  )}
                  <div className="flex-1 min-w-0">
                    <a
                      href={article.link}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="font-semibold hover:underline"
                    >
                      {article.title}
                    </a>
                    <p className="text-sm text-muted-foreground mt-1">
                      {article.author && `${article.author} · `}
                      {article.publishedAt &&
                        new Date(article.publishedAt).toLocaleString()}
                    </p>
                    {article.summary && (
                      <p className="text-sm mt-2 line-clamp-3">
                        {article.summary}
                      </p>
                    )}
                  </div>
                </div>
              </div>
            ))
          )}
        </div>
      </ScrollArea>
    </div>
  );
}
