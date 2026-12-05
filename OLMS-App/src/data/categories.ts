export const BOOK_CATEGORIES = [
  "Programming",
  "History",
  "Religion",
  "Science",
  "Literature",
  "Business",
  "Self-Development",
  "Philosophy",
] as const;

export const DEFAULT_COVER_URL = "/images/covers/default-cover.svg";

export function resolveCoverUrl(coverImageUrl?: string | null): string {
  if (!coverImageUrl || !coverImageUrl.trim()) return DEFAULT_COVER_URL;
  const trimmed = coverImageUrl.trim();
  if (trimmed.startsWith("http://") || trimmed.startsWith("https://") || trimmed.startsWith("data:") || trimmed.startsWith("blob:")) {
    return trimmed;
  }
  if (trimmed.startsWith("/uploads/")) {
    const apiBase =
      (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
      "http://localhost:5000";
    return `${apiBase}${trimmed}`;
  }
  return trimmed;
}
