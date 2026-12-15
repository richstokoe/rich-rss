import { useState, useEffect } from "react";
import { Plus, Trash2, RefreshCw } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ScrollArea } from "@/components/ui/scroll-area";

interface Feed {
  id: string;
  url: string;
  tenantId: string;
  createdAt: string;
  isHealthy: boolean;
  lastError?: string;
  lastFailureAt?: string;
}

export function SettingsPage() {
  const [feeds, setFeeds] = useState<Feed[]>([]);
  const [newFeedUrl, setNewFeedUrl] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadFeeds = async () => {
    try {
      const response = await fetch("/api/feeds");
      if (!response.ok) throw new Error("Failed to load feeds");
      const data = await response.json();
      setFeeds(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unknown error");
    }
  };

  useEffect(() => {
    loadFeeds();
  }, []);

  const handleAddFeed = async () => {
    if (!newFeedUrl.trim()) return;

    setIsLoading(true);
    setError(null);

    try {
      const response = await fetch("/api/feeds", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ url: newFeedUrl.trim() }),
      });

      if (!response.ok) {
        const data = await response.json();
        throw new Error(data.error || "Failed to add feed");
      }

      setNewFeedUrl("");
      await loadFeeds();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unknown error");
    } finally {
      setIsLoading(false);
    }
  };

  const handleDeleteFeed = async (feedId: string) => {
    try {
      const response = await fetch(`/api/feeds/${feedId}`, {
        method: "DELETE",
      });
      if (!response.ok) throw new Error("Failed to delete feed");
      await loadFeeds();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unknown error");
    }
  };

  const handleRefreshFeed = async (feedId: string) => {
    setIsLoading(true);
    try {
      const response = await fetch(`/api/feeds/${feedId}/refresh`, {
        method: "POST",
      });
      if (!response.ok) throw new Error("Failed to refresh feed");
      await loadFeeds();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unknown error");
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="flex h-screen flex-col">
      <div className="border-b p-4">
        <h1 className="text-2xl font-bold">Settings</h1>
        <p className="text-sm text-muted-foreground">
          Manage your RSS/Atom feeds
        </p>
      </div>

      <ScrollArea className="flex-1">
        <div className="container mx-auto p-4 space-y-6">
          {/* Add Feed Section */}
          <div className="rounded-lg border p-6">
            <h3 className="text-lg font-semibold mb-2">Add New Feed</h3>
            <p className="text-sm text-muted-foreground mb-4">
              Enter the URL of an RSS or Atom feed to subscribe
            </p>
            <div className="flex gap-2">
              <Input
                placeholder="https://example.com/feed.xml"
                value={newFeedUrl}
                onChange={(e) => setNewFeedUrl(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && handleAddFeed()}
                disabled={isLoading}
              />
              <Button
                onClick={handleAddFeed}
                disabled={isLoading || !newFeedUrl.trim()}
              >
                <Plus className="size-4" />
                Add Feed
              </Button>
            </div>
            {error && <p className="mt-2 text-sm text-destructive">{error}</p>}
          </div>

          {/* Feeds List */}
          <div>
            <h2 className="text-xl font-semibold mb-3">Your Feeds</h2>
            {feeds.length === 0 ? (
              <p className="text-muted-foreground">
                No feeds yet. Add one above to get started.
              </p>
            ) : (
              <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
                {feeds.map((feed) => (
                  <div key={feed.id} className="rounded-lg border p-4">
                    <div className="flex items-start justify-between mb-2">
                      <div className="flex-1 min-w-0">
                        <h4 className="font-medium text-sm truncate">
                          {feed.url}
                        </h4>
                        <p className="text-xs text-muted-foreground">
                          Added {new Date(feed.createdAt).toLocaleDateString()}
                        </p>
                      </div>
                      <span
                        className={`inline-flex items-center rounded-full px-2 py-1 text-xs font-medium ${
                          feed.isHealthy
                            ? "bg-green-100 text-green-800"
                            : "bg-red-100 text-red-800"
                        }`}
                      >
                        {feed.isHealthy ? "Healthy" : "Error"}
                      </span>
                    </div>
                    {!feed.isHealthy && feed.lastError && (
                      <p className="text-xs text-destructive mb-2">
                        {feed.lastError}
                      </p>
                    )}
                    <div className="flex gap-2">
                      <Button
                        size="sm"
                        variant="outline"
                        onClick={() => handleRefreshFeed(feed.id)}
                        disabled={isLoading}
                      >
                        <RefreshCw className="size-4" />
                        Refresh
                      </Button>
                      <Button
                        size="sm"
                        variant="destructive"
                        onClick={() => handleDeleteFeed(feed.id)}
                      >
                        <Trash2 className="size-4" />
                        Delete
                      </Button>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </ScrollArea>
    </div>
  );
}
