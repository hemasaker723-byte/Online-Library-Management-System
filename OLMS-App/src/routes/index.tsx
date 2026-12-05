import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { BookMarked, ChevronLeft, ChevronRight, RefreshCw, Search } from "lucide-react";
import { useRef, useState } from "react";

import { BookCover, Card, Page, StatusBadge } from "@/components/library-ui";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import type { Book } from "@/data/mock-data";
import { useLibrary } from "@/lib/library-store";

const DESCRIPTION =
  "Search the Hurghada University Library catalog, see what is available, and borrow, renew or reserve books.";

const HOME_CATEGORY_SECTIONS = ["Programming", "History", "Science", "Literature"] as const;

export const Route = createFileRoute("/")({
  head: () => ({
    meta: [
      { title: "Hurghada University Library" },
      { name: "description", content: DESCRIPTION },
      { property: "og:title", content: "Hurghada University Library" },
      { property: "og:description", content: DESCRIPTION },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary" },
    ],
  }),
  component: Index,
});

const SERVICES = [
  {
    icon: Search,
    title: "Search the catalog",
    text: "Find books by title, author, ISBN or category, and see if they are on the shelf.",
  },
  {
    icon: RefreshCw,
    title: "Borrow and renew",
    text: "See your loans and due dates, and renew a book when no one else is waiting for it.",
  },
  {
    icon: BookMarked,
    title: "Reserve a book",
    text: "Join the waiting list for a borrowed book. We tell you here when it is ready.",
  },
];

function CategoryCarousel({ category, books }: { category: string; books: Book[] }) {
  const trackRef = useRef<HTMLDivElement>(null);

  if (books.length === 0) return null;

  const scrollStep = (dir: -1 | 1) => {
    trackRef.current?.scrollBy({ left: dir * 260, behavior: "smooth" });
  };

  return (
    <section className="mt-14">
      <div className="flex items-end justify-between gap-4">
        <div>
          <h2 className="font-serif text-2xl font-semibold text-primary">{category}</h2>
          <p className="mt-1 text-sm text-muted-foreground">Selected titles from {category}</p>
        </div>
        <Link
          to="/catalog"
          search={{ category }}
          className="text-sm font-medium text-primary underline underline-offset-4"
        >
          See all
        </Link>
      </div>

      {/* Flush-aligned track centered with heading & See all; arrows sit outside in the margins */}
      <div className="relative mt-5">
        <Button
          type="button"
          size="icon"
          variant="outline"
          className="absolute left-1 top-1/2 z-10 size-10 -translate-y-1/2 rounded-full border-primary/20 bg-card/95 shadow-md backdrop-blur-sm hover:bg-primary hover:text-primary-foreground xl:-left-14"
          aria-label={`Scroll ${category} left`}
          onClick={() => scrollStep(-1)}
        >
          <ChevronLeft className="size-5" />
        </Button>

        <div
          ref={trackRef}
          className="flex gap-5 overflow-x-auto pb-6 pt-2 scroll-smooth"
          style={{ scrollbarWidth: "none" }}
        >
          {books.map((book) => (
            <Link
              key={book.id}
              to="/books/$bookId"
              params={{ bookId: book.id }}
              className="group relative flex w-44 shrink-0 flex-col rounded-md border bg-card p-3 shadow-[0_14px_24px_-10px_rgba(0,0,0,0.28)] transition-all duration-200 hover:-translate-y-1 hover:border-primary/40 hover:shadow-[0_20px_30px_-10px_rgba(0,0,0,0.38)] sm:w-48"
            >
              <div className="relative">
                <BookCover book={book} className="shadow-[0_10px_18px_-6px_rgba(0,0,0,0.35)]" />
                <div
                  aria-hidden="true"
                  className="mx-auto mt-1 h-2 w-4/5 rounded-full bg-black/20 blur-sm transition-opacity group-hover:bg-black/30"
                />
              </div>
              <h3
                dir="auto"
                className="mt-2 line-clamp-2 font-serif text-sm font-semibold leading-snug text-foreground group-hover:text-primary"
              >
                {book.title}
              </h3>
              <p dir="auto" className="mt-1 line-clamp-1 text-xs text-muted-foreground">
                {book.author}
              </p>
              <div className="mt-auto pt-2">
                <StatusBadge status={book.status} />
              </div>
            </Link>
          ))}
        </div>

        <Button
          type="button"
          size="icon"
          variant="outline"
          className="absolute right-1 top-1/2 z-10 size-10 -translate-y-1/2 rounded-full border-primary/20 bg-card/95 shadow-md backdrop-blur-sm hover:bg-primary hover:text-primary-foreground xl:-right-14"
          aria-label={`Scroll ${category} right`}
          onClick={() => scrollStep(1)}
        >
          <ChevronRight className="size-5" />
        </Button>
      </div>
    </section>
  );
}

function Index() {
  const { data, currentUser, ready } = useLibrary();
  const navigate = useNavigate();
  const [query, setQuery] = useState("");

  return (
    <>
      <section className="relative overflow-hidden border-b bg-primary">
        <img
          src="/images/home-hero.jpg"
          alt=""
          aria-hidden="true"
          className="absolute inset-0 h-full w-full object-cover object-center"
        />
        <div
          aria-hidden="true"
          className="absolute inset-0 bg-gradient-to-b from-black/65 via-black/55 to-black/70"
        />
        <div className="relative mx-auto max-w-3xl px-4 py-20 text-center sm:py-28">
          <p className="text-sm font-semibold uppercase tracking-widest text-amber-200">Welcome</p>
          <h1 className="mt-3 font-serif text-4xl font-semibold leading-tight text-white drop-shadow-sm sm:text-5xl">
            Hurghada University Library
          </h1>
          <p className="mx-auto mt-4 max-w-xl text-lg text-white/90">
            Search our collection, check what is available, and keep track of the books you borrow.
          </p>

          <form
            role="search"
            className="mx-auto mt-8 flex max-w-xl gap-2 rounded-lg bg-white/95 p-1.5 shadow-lg backdrop-blur-sm"
            onSubmit={(event) => {
              event.preventDefault();
              const q = query.trim();
              void navigate({ to: "/catalog", search: q ? { q } : {} });
            }}
          >
            <Input
              type="search"
              aria-label="Search the catalog"
              placeholder="Search by title, author, ISBN or category"
              className="h-11 border-0 bg-transparent text-foreground shadow-none focus-visible:ring-0"
              maxLength={100}
              value={query}
              onChange={(event) => setQuery(event.target.value)}
            />
            <Button type="submit" className="h-11 shrink-0 px-5">
              <Search aria-hidden /> Search
            </Button>
          </form>

          <div className="mt-6 flex flex-wrap items-center justify-center gap-x-5 gap-y-2 text-sm">
            <Link to="/catalog" className="font-medium text-white underline underline-offset-4 hover:text-amber-200">
              Browse the full catalog
            </Link>
            {ready && !currentUser && (
              <>
                <Link to="/login" className="text-white/90 underline underline-offset-4 hover:text-amber-200">
                  Login
                </Link>
                <Link to="/register" className="text-white/90 underline underline-offset-4 hover:text-amber-200">
                  Register
                </Link>
              </>
            )}
            {ready && currentUser?.role === "member" && (
              <Link to="/my-borrows" className="text-white/90 underline underline-offset-4 hover:text-amber-200">
                Go to My Borrows
              </Link>
            )}
            {ready && currentUser?.role === "librarian" && (
              <Link to="/dashboard" className="text-white/90 underline underline-offset-4 hover:text-amber-200">
                Go to the Dashboard
              </Link>
            )}
          </div>
        </div>
      </section>

      <Page>
        <section className="grid gap-5 md:grid-cols-3">
          {SERVICES.map((service) => (
            <Card key={service.title}>
              <service.icon className="size-6 text-gold" aria-hidden />
              <h2 className="mt-3 text-xl font-semibold">{service.title}</h2>
              <p className="mt-2 text-sm text-muted-foreground">{service.text}</p>
            </Card>
          ))}
        </section>

        {HOME_CATEGORY_SECTIONS.map((category) => (
          <CategoryCarousel
            key={category}
            category={category}
            books={data.books.filter((b) => b.category === category).slice(0, 6)}
          />
        ))}
      </Page>
    </>
  );
}
