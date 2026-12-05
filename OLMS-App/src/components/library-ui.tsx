import { Link } from "@tanstack/react-router";
import type { ReactNode } from "react";

import { Button } from "@/components/ui/button";
import { DEFAULT_COVER_URL, resolveCoverUrl } from "@/data/categories";
import type { Book } from "@/data/mock-data";
import { useLibrary, type ActionResult } from "@/lib/library-store";
import { cn } from "@/lib/utils";

export const fieldClass =
  "w-full rounded-md border border-input bg-card px-3 py-1.5 text-base shadow-sm focus-visible:outline-hidden focus-visible:ring-1 focus-visible:ring-ring md:text-sm";

export function Page({ children, narrow = false }: { children: ReactNode; narrow?: boolean }) {
  return (
    <div className={cn("mx-auto px-4 py-10 sm:py-12", narrow ? "max-w-md" : "max-w-6xl")}>
      {children}
    </div>
  );
}

export function PageTitle({ title, intro }: { title: string; intro?: string }) {
  return (
    <div className="mb-8">
      <h1 className="text-3xl font-semibold text-primary sm:text-4xl">{title}</h1>
      {intro && <p className="mt-2 max-w-2xl text-muted-foreground">{intro}</p>}
    </div>
  );
}

export function Card({ children, className }: { children: ReactNode; className?: string }) {
  return (
    <div className={cn("rounded-md border bg-card p-5 shadow-card sm:p-6", className)}>
      {children}
    </div>
  );
}

type BookWithCover = Book & { coverImageUrl?: string | null };

export function BookCover({ book, className }: { book: BookWithCover; className?: string }) {
  const src = resolveCoverUrl(book.coverImageUrl);
  return (
    <div
      className={cn(
        "aspect-[2/3] w-full overflow-hidden rounded-sm border bg-muted shadow-sm",
        className,
      )}
    >
      <img
        src={src}
        alt={`Cover of ${book.title}`}
        loading="lazy"
        className="h-full w-full object-cover"
        onError={(event) => {
          const img = event.currentTarget;
          if (!img.src.endsWith(DEFAULT_COVER_URL)) {
            img.src = DEFAULT_COVER_URL;
          }
        }}
      />
    </div>
  );
}

const TONES: Record<string, string> = {
  Available: "bg-success text-success-foreground",
  "On time": "bg-success text-success-foreground",
  Paid: "bg-success text-success-foreground",
  Completed: "bg-muted text-muted-foreground",
  Borrowed: "bg-muted text-muted-foreground",
  Waiting: "bg-muted text-muted-foreground",
  Ready: "bg-warning text-warning-foreground",
  Overdue: "bg-danger text-danger-foreground",
  Unpaid: "bg-danger text-danger-foreground",
};

export function StatusBadge({ status }: { status: string }) {
  return (
    <span
      className={cn(
        "inline-flex items-center whitespace-nowrap rounded-sm px-2 py-0.5 text-xs font-semibold",
        TONES[status] ?? "bg-muted text-muted-foreground",
      )}
    >
      {status}
    </span>
  );
}

export function Notice({ tone, children }: { tone: "success" | "error" | "info"; children: ReactNode }) {
  return (
    <p
      role={tone === "error" ? "alert" : "status"}
      className={cn(
        "rounded-md border px-4 py-3 text-sm",
        tone === "success" && "border-success-foreground/20 bg-success text-success-foreground",
        tone === "error" && "border-danger-foreground/20 bg-danger text-danger-foreground",
        tone === "info" && "border-warning-foreground/20 bg-warning text-warning-foreground",
      )}
    >
      {children}
    </p>
  );
}

export function ResultNotice({ result }: { result: ActionResult | null }) {
  if (!result) return null;
  return (
    <Notice tone={result.ok ? "success" : "error"}>{result.ok ? result.message : result.reason}</Notice>
  );
}

export function EmptyState({ children }: { children: ReactNode }) {
  return (
    <p className="rounded-md border border-dashed px-4 py-8 text-center text-sm text-muted-foreground">
      {children}
    </p>
  );
}

export function RoleGate({
  allow,
  children,
}: {
  allow: "visitor" | "member" | "librarian";
  children: ReactNode;
}) {
  const { currentUser, ready } = useLibrary();
  if (!ready) return <p className="py-20 text-center text-muted-foreground">Loading...</p>;

  const role = currentUser?.role ?? "visitor";
  if (role === allow) return <>{children}</>;

  const message =
    allow === "visitor"
      ? "You are already logged in."
      : role === "visitor"
        ? `Please log in as a ${allow} to open this page.`
        : `This page is only for ${allow}s.`;

  return (
    <Page narrow>
      <Card className="text-center">
        <h1 className="text-2xl font-semibold text-primary">You cannot open this page</h1>
        <p className="mt-2 text-muted-foreground">{message}</p>
        <div className="mt-6 flex justify-center gap-3">
          {role === "visitor" && (
            <Button asChild>
              <Link to="/login">Go to login</Link>
            </Button>
          )}
          <Button asChild variant="outline">
            <Link to="/">Back to home</Link>
          </Button>
        </div>
      </Card>
    </Page>
  );
}
