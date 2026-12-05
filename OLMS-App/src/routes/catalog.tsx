import { createFileRoute, Link } from "@tanstack/react-router";

import { BookCover, EmptyState, fieldClass, Page, StatusBadge } from "@/components/library-ui";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { BOOK_CATEGORIES } from "@/data/categories";
import { useLibrary } from "@/lib/library-store";

interface CatalogSearch {
  q?: string;
  category?: string;
  language?: string;
  year?: string;
  availability?: string;
}

const KEYS = ["q", "category", "language", "year", "availability"] as const;
const DESCRIPTION =
  "Search the Hurghada University Library catalog by title, author, ISBN or category, and filter by language, year and availability.";

export const Route = createFileRoute("/catalog")({
  validateSearch: (search: Record<string, unknown>): CatalogSearch => {
    const result: CatalogSearch = {};
    for (const key of KEYS) {
      const value = search[key];
      if (typeof value === "string" && value) result[key] = value.slice(0, 100);
      else if (typeof value === "number") result[key] = String(value);
    }
    return result;
  },
  head: () => ({
    meta: [
      { title: "Catalog — Hurghada University Library" },
      { name: "description", content: DESCRIPTION },
      { property: "og:title", content: "Catalog — Hurghada University Library" },
      { property: "og:description", content: DESCRIPTION },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary" },
    ],
  }),
  component: CatalogPage,
});

function CatalogPage() {
  const { data } = useLibrary();
  const search = Route.useSearch();
  const navigate = Route.useNavigate();

  const setFilter = (key: (typeof KEYS)[number], value: string) => {
    void navigate({
      to: ".",
      replace: true,
      search: (prev) => {
        const next = { ...prev };
        if (value) next[key] = value;
        else delete next[key];
        return next;
      },
    });
  };

  const unique = (values: string[]) => [...new Set(values)].sort();
  const categories = [...BOOK_CATEGORIES];
  const languages = unique(data.books.map((b) => b.language));
  const years = [...new Set(data.books.map((b) => b.year))].sort((a, b) => b - a);

  const q = (search.q ?? "").trim().toLowerCase();
  const results = data.books
    .filter((book) => {
      if (search.category && book.category !== search.category) return false;
      if (search.language && book.language !== search.language) return false;
      if (search.year && String(book.year) !== search.year) return false;
      if (search.availability && book.status !== search.availability) return false;
      if (!q) return true;
      return [book.title, book.author, book.isbn, book.category].some((field) =>
        field.toLowerCase().includes(q),
      );
    })
    .sort((a, b) => a.title.localeCompare(b.title));

  const hasFilters = KEYS.some((key) => search[key]);
  const filters = [
    { key: "category", label: "Category", options: categories },
    { key: "language", label: "Language", options: languages },
    { key: "year", label: "Year", options: years.map(String) },
    { key: "availability", label: "Availability", options: ["Available", "Borrowed", "Ready"] },
  ] as const;

  return (
    <Page>
      {/* Slim wide hero banner with Catalog title & description overlaid directly on top */}
      <div className="relative mb-6 overflow-hidden rounded-lg border shadow-card">
        <img
          src="/images/catalog-banner.jpg"
          alt="Hurghada University Library bookshelves"
          className="absolute inset-0 h-full w-full object-cover object-center"
        />
        <div
          aria-hidden="true"
          className="absolute inset-0 bg-gradient-to-r from-black/75 via-black/60 to-black/40"
        />
        <div className="relative px-6 py-8 sm:px-8 sm:py-10">
          <h1 className="font-serif text-3xl font-semibold text-white drop-shadow-sm sm:text-4xl">
            Catalog
          </h1>
          <p className="mt-2 max-w-2xl text-sm text-white/90 sm:text-base">
            Search all the books in Hurghada University Library and see which ones are available.
          </p>
        </div>
      </div>

      <form
        role="search"
        className="rounded-md border bg-card p-4 shadow-card sm:p-5"
        onSubmit={(event) => event.preventDefault()}
      >
        <Label htmlFor="catalog-search">Search</Label>
        <Input
          id="catalog-search"
          type="search"
          className="mt-1.5 h-10 bg-background"
          placeholder="Title, author, ISBN or category"
          maxLength={100}
          value={search.q ?? ""}
          onChange={(event) => setFilter("q", event.target.value)}
        />
        <div className="mt-4 grid grid-cols-2 gap-4 lg:grid-cols-4">
          {filters.map((filter) => (
            <div key={filter.key}>
              <Label htmlFor={`filter-${filter.key}`}>{filter.label}</Label>
              <select
                id={`filter-${filter.key}`}
                className={`${fieldClass} mt-1.5 h-9`}
                value={search[filter.key] ?? ""}
                onChange={(event) => setFilter(filter.key, event.target.value)}
              >
                <option value="">All</option>
                {filter.options.map((option) => (
                  <option key={option} value={option}>
                    {option}
                  </option>
                ))}
              </select>
            </div>
          ))}
        </div>
      </form>

      <div className="mt-8 flex items-center justify-between gap-4">
        <p className="text-sm text-muted-foreground" role="status">
          {results.length} {results.length === 1 ? "book" : "books"} found
        </p>
        {hasFilters && (
          <Button asChild variant="ghost" size="sm">
            <Link to="/catalog">Clear search and filters</Link>
          </Button>
        )}
      </div>

      {results.length === 0 ? (
        <div className="mt-4">
          <EmptyState>
            No books match your search. Try a different word or remove some filters.
          </EmptyState>
        </div>
      ) : (
        <ul className="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {results.map((book) => (
            <li key={book.id}>
              <Link
                to="/books/$bookId"
                params={{ bookId: book.id }}
                className="flex h-full gap-4 rounded-md border bg-card p-4 shadow-card transition-colors hover:border-primary/40"
              >
                <BookCover book={book} className="w-20 shrink-0 self-start" />
                <div className="min-w-0 flex-1">
                  <h2 dir="auto" className="font-serif text-lg font-semibold leading-snug">
                    {book.title}
                  </h2>
                  <p dir="auto" className="mt-1 text-sm text-muted-foreground">
                    {book.author}
                  </p>
                  <p className="mt-1 text-xs text-muted-foreground">
                    {book.category} · {book.language} · {book.year}
                  </p>
                  <div className="mt-3">
                    <StatusBadge status={book.status} />
                  </div>
                </div>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </Page>
  );
}
