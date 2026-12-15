# Feature: RSS Fetch & Parse Engine

**Status:** Draft — awaiting owner approval
**Scope:** The ingestion pipeline only: feed registration → fetch → parse → dedupe → store. Reading-list UI, read/unread state, search, OPML import/export and agentic chat integration are separate features built on top of this one.

## Customer benefit

A reader that works the moment you paste a URL. Every subscribed source shows up as clean, de-duplicated articles — no duplicates, no broken feeds dragging others down, and fresh content without the user lifting a finger. The engine is also the foundation every later feature (reading list, search, agents) reads from.

## Personas

| Persona                                  | Who they are                                                                        | What they need from this feature                                                                 |
| ---------------------------------------- | ----------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------ |
| **Sam, the casual reader**               | Reads news on phone/laptop a few times a day; adds 2–5 feeds                        | Feeds appear instantly after adding; nothing to configure                                        |
| **Priya, the source curator**            | Tracks 30–100 sources for research or work                                          | Reliable background freshness; broken feeds flagged, not fatal; no duplicates polluting her list |
| **Rich, the tenant admin / single user** | Runs the multi-tenant web app; also uses the packaged Electron app as a single user | Strict data isolation between tenants; Electron works out of the box with one default tenant     |

## Persona Journeys

### 1. Sam adds his first feed

1. Sam pastes `https://example.com/blog/feed.xml` into "Add feed".
2. The engine validates it's a real RSS/Atom feed (not an HTML page, not unreachable).
3. First fetch runs immediately; parsed articles are stored and available to the reading list within seconds.
4. Later visits show new posts automatically — Sam never refreshes by hand.

### 2. Priya curates 50 feeds, one of them dies

1. Priya adds feeds over weeks; a background poller keeps them fresh at a configurable interval (default 30 min).
2. One feed's server starts returning errors. The engine marks _that_ feed as failing with the last error recorded — the other 49 keep updating normally.
3. Re-fetching unchanged feeds costs almost nothing: conditional requests (ETag / Last-Modified) mean a `304` returns no body to parse or store.
4. A feed that comes back to life recovers on its own; no manual intervention.

### 3. Rich provisions tenants / launches the Electron app

1. In the web app, each tenant's feeds and articles are strictly isolated — Tenant A can never see Tenant B's data, even under load or after a restart.
2. The Electron package runs as a single-user app against one default tenant; no login, no setup, same engine underneath.

## Acceptance Criteria

1. **Feed registration** — Adding a valid RSS 2.0 or Atom feed URL succeeds and the feed is listed with its status. Invalid input (non-feed content, unreachable host, malformed XML) is rejected with a clear, per-feed error message.
2. **Normalization** — Every parsed article maps to one common model: stable id/GUID, title, link, published date, author, summary/content, and the feed it came from. RSS 2.0 and Atom feeds produce identical normalized output for equivalent content.
3. **De-duplication** — Re-fetching a feed never creates duplicate articles; only genuinely new items are appended. Duplicate detection uses GUID when present, falling back to link + published date.
4. **Failure isolation** — A failing feed (timeout, HTTP error, parse error) is recorded against that feed only (status + last error + timestamp). One bad feed never blocks or crashes the fetch of others.
5. **Polite fetching** — Conditional requests use ETag/Last-Modified; a `304` response stores nothing new. Fetches have a timeout (~10s) and a maximum response size cap, with a descriptive User-Agent.
6. **Freshness** — On-demand refresh returns newly fetched items within seconds of completion. Background polling runs on a configurable interval (default 30 minutes), per-feed override allowed later.
7. **Tenant isolation** — All feeds and articles are scoped to a tenant; queries never cross tenant boundaries. The Electron single-user mode resolves to one default tenant with identical behavior.
8. **Testability** — Fetch/parse/dedupe logic is unit-testable against fixture feed documents (valid RSS 2.0, valid Atom, malformed, non-feed HTML, empty feed) without network access; integration tests cover the poller and store against SQLite.

## High Level Customer Expectations

_Product-lens view of how this feature should feel and what it promises — not an implementation spec._

**"Paste a URL, get articles."** The engine's promise is zero-friction ingestion: any well-formed RSS 2.0 or Atom feed becomes a stream of clean articles with no configuration, no mapping, no maintenance. If a feed can't be ingested, the reason is shown against that feed — never as a cryptic global failure.

**Reliability over speed.** Readers tolerate minutes-old content; they don't tolerate duplicates, crashes, or one dead source taking down the app. The engine degrades per-feed: failing feeds are quarantined with visible status, healthy feeds keep flowing, and recovery is automatic when the source recovers.

**Invisible efficiency.** Bandwidth and server load stay low through conditional requests and sane polling intervals — important both for tenant fairness in the web app and for battery/disk life in the Electron package.

**Isolation by construction.** Tenant boundaries are enforced at the data layer, not bolted on: every stored row carries its tenant, every query is scoped. The single-user Electron build is the same engine with one implicit tenant — no special-cased code paths.

**A stable contract for what comes next.** The normalized article store (id, title, link, date, author, content, feed, tenant) is the API that reading lists, search and — later — agentic features consume. Later features must not need to know how feeds were fetched or parsed; they only see clean, deduplicated, tenant-scoped articles.
