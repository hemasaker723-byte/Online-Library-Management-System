import { useState } from "react";

import { BookCover, Card, EmptyState, fieldClass, Notice, ResultNotice, StatusBadge } from "@/components/library-ui";
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { BOOK_CATEGORIES, resolveCoverUrl } from "@/data/categories";
import type { Book } from "@/data/mock-data";
import { olmsApi } from "@/lib/api-client";
import { apiActions, useAction, useLibrary } from "@/lib/library-store";

type BookWithCover = Book & { coverImageUrl?: string | null };

const MAX_BYTES = 2 * 1024 * 1024; // 2 MB
const ALLOWED_TYPES = new Set(["image/jpeg", "image/jpg", "image/png", "image/webp"]);
const EMPTY = {
  title: "",
  author: "",
  isbn: "",
  category: "Programming",
  language: "English",
  year: "",
  coverImageUrl: "",
};

export function ManageBooks() {
  const { data } = useLibrary();
  const list = useAction();
  const form = useAction();
  const [filter, setFilter] = useState("");
  const [editing, setEditing] = useState("new");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [values, setValues] = useState(EMPTY);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const [uploadError, setUploadError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [removing, setRemoving] = useState<Book | null>(null);

  const q = filter.trim().toLowerCase();
  const books = (data.books as BookWithCover[])
    .filter((b) => !q || [b.title, b.author, b.isbn, b.category].some((f) => f.toLowerCase().includes(q)))
    .sort((a, b) => a.title.localeCompare(b.title));

  const open = (book?: BookWithCover) => {
    form.clear();
    setUploadError(null);
    setSelectedFile(null);
    if (book) {
      setValues({
        title: book.title,
        author: book.author,
        isbn: book.isbn,
        category: book.category,
        language: book.language,
        year: String(book.year),
        coverImageUrl: book.coverImageUrl ?? "",
      });
      setPreviewUrl(book.coverImageUrl ? resolveCoverUrl(book.coverImageUrl) : null);
      setEditing(book.id);
    } else {
      setValues(EMPTY);
      setPreviewUrl(null);
      setEditing("new");
    }
    setDialogOpen(true);
  };

  const handleFileChange = (file: File | null) => {
    setUploadError(null);
    if (!file) {
      setSelectedFile(null);
      setPreviewUrl(values.coverImageUrl ? resolveCoverUrl(values.coverImageUrl) : null);
      return;
    }
    if (!ALLOWED_TYPES.has(file.type)) {
      setUploadError("Only JPG, PNG, and WEBP images are allowed.");
      setSelectedFile(null);
      return;
    }
    if (file.size > MAX_BYTES) {
      setUploadError("Image size must not exceed 2 MB.");
      setSelectedFile(null);
      return;
    }
    setSelectedFile(file);
    setPreviewUrl(URL.createObjectURL(file));
  };

  const save = async () => {
    if (uploadError) return;
    setSaving(true);
    try {
      let coverUrl: string | null = values.coverImageUrl || null;
      if (selectedFile) {
        const uploaded = await olmsApi.uploadBookCover(selectedFile);
        if (!uploaded.ok || !uploaded.data?.url) {
          setUploadError(uploaded.reason || "Failed to upload cover image.");
          return;
        }
        coverUrl = uploaded.data.url;
      }

      const input = {
        title: values.title,
        author: values.author,
        isbn: values.isbn,
        category: values.category,
        language: values.language,
        year: Number(values.year),
        coverImageUrl: coverUrl,
      };

      const result = await form.act(() =>
        editing === "new" ? apiActions.addBook(input) : apiActions.updateBook(editing, input),
      );
      if (result.ok) {
        await list.act(() => result);
        form.clear();
        setDialogOpen(false);
      }
    } catch (err) {
      setUploadError(err instanceof Error ? err.message : "Failed to save book.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <section aria-labelledby="books-heading" className="space-y-4">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 id="books-heading" className="text-2xl font-semibold">
            Manage Books
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">Each book is one copy. A new book starts as Available.</p>
        </div>
        <Button onClick={() => open()}>Add a book</Button>
      </div>

      <Input
        type="search"
        aria-label="Find a book"
        placeholder="Find by title, author, ISBN or category"
        className="max-w-sm bg-card"
        value={filter}
        onChange={(event) => setFilter(event.target.value)}
      />

      <ResultNotice result={list.result} />

      {books.length === 0 ? (
        <EmptyState>No books match.</EmptyState>
      ) : (
        <Card className="overflow-x-auto p-0 sm:p-0">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Cover</TableHead>
                <TableHead>Title</TableHead>
                <TableHead>Author</TableHead>
                <TableHead>ISBN</TableHead>
                <TableHead>Category</TableHead>
                <TableHead>Language</TableHead>
                <TableHead>Year</TableHead>
                <TableHead>Status</TableHead>
                <TableHead className="text-right">Actions</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {books.map((book) => (
                <TableRow key={book.id}>
                  <TableCell>
                    <BookCover book={book} className="w-10 shrink-0" />
                  </TableCell>
                  <TableCell dir="auto" className="min-w-44 font-medium">
                    {book.title}
                  </TableCell>
                  <TableCell dir="auto" className="min-w-36">
                    {book.author}
                  </TableCell>
                  <TableCell className="whitespace-nowrap">{book.isbn}</TableCell>
                  <TableCell className="whitespace-nowrap">{book.category}</TableCell>
                  <TableCell>{book.language}</TableCell>
                  <TableCell>{book.year}</TableCell>
                  <TableCell>
                    <StatusBadge status={book.status} />
                  </TableCell>
                  <TableCell>
                    <div className="flex justify-end gap-2">
                      <Button size="sm" variant="outline" aria-label={`Edit ${book.title}`} onClick={() => open(book)}>
                        Edit
                      </Button>
                      <Button
                        size="sm"
                        variant="outline"
                        className="text-destructive"
                        aria-label={`Remove ${book.title}`}
                        onClick={() => setRemoving(book)}
                      >
                        Remove
                      </Button>
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </Card>
      )}

      <Dialog open={dialogOpen} onOpenChange={setDialogOpen}>
        <DialogContent className="max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="font-serif text-xl">{editing === "new" ? "Add a book" : "Edit book"}</DialogTitle>
            <DialogDescription>Fill in all required fields and optionally upload a cover image.</DialogDescription>
          </DialogHeader>
          <form
            className="space-y-4"
            onSubmit={(event) => {
              event.preventDefault();
              void save();
            }}
          >
            <div className="grid gap-4 sm:grid-cols-2">
              <div className="sm:col-span-2">
                <Label htmlFor="book-title">Title</Label>
                <Input
                  id="book-title"
                  dir="auto"
                  className="mt-1.5"
                  maxLength={250}
                  required
                  value={values.title}
                  onChange={(event) => setValues((v) => ({ ...v, title: event.target.value }))}
                />
              </div>

              <div className="sm:col-span-2">
                <Label htmlFor="book-author">Author</Label>
                <Input
                  id="book-author"
                  dir="auto"
                  className="mt-1.5"
                  maxLength={200}
                  required
                  value={values.author}
                  onChange={(event) => setValues((v) => ({ ...v, author: event.target.value }))}
                />
              </div>

              <div>
                <Label htmlFor="book-isbn">ISBN</Label>
                <Input
                  id="book-isbn"
                  className="mt-1.5"
                  maxLength={32}
                  required
                  value={values.isbn}
                  onChange={(event) => setValues((v) => ({ ...v, isbn: event.target.value }))}
                />
              </div>

              <div>
                <Label htmlFor="book-category">Category</Label>
                <select
                  id="book-category"
                  className={`${fieldClass} mt-1.5 h-9`}
                  required
                  value={values.category}
                  onChange={(event) => setValues((v) => ({ ...v, category: event.target.value }))}
                >
                  {BOOK_CATEGORIES.map((cat) => (
                    <option key={cat} value={cat}>
                      {cat}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <Label htmlFor="book-language">Language</Label>
                <select
                  id="book-language"
                  className={`${fieldClass} mt-1.5 h-9`}
                  required
                  value={values.language}
                  onChange={(event) => setValues((v) => ({ ...v, language: event.target.value }))}
                >
                  <option value="English">English</option>
                  <option value="Arabic">Arabic</option>
                </select>
              </div>

              <div>
                <Label htmlFor="book-year">Year</Label>
                <Input
                  id="book-year"
                  className="mt-1.5"
                  inputMode="numeric"
                  maxLength={4}
                  required
                  value={values.year}
                  onChange={(event) => setValues((v) => ({ ...v, year: event.target.value }))}
                />
              </div>

              <div className="sm:col-span-2">
                <Label htmlFor="book-cover">Cover image (JPG, PNG, WEBP — max 2 MB)</Label>
                <Input
                  id="book-cover"
                  type="file"
                  accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
                  className="mt-1.5 cursor-pointer"
                  onChange={(event) => handleFileChange(event.target.files?.[0] ?? null)}
                />
                {previewUrl && (
                  <div className="mt-3 flex items-center gap-3">
                    <img
                      src={previewUrl}
                      alt="Book cover preview"
                      className="h-24 w-16 rounded-sm border object-cover shadow-sm"
                    />
                    <span className="text-xs text-muted-foreground">
                      {selectedFile ? selectedFile.name : "Current cover image"}
                    </span>
                  </div>
                )}
              </div>
            </div>

            {uploadError && <Notice tone="error">{uploadError}</Notice>}
            <ResultNotice result={form.result} />

            <DialogFooter>
              <Button type="button" variant="outline" onClick={() => setDialogOpen(false)}>
                Cancel
              </Button>
              <Button type="submit" disabled={saving}>
                {saving ? "Saving..." : editing === "new" ? "Add book" : "Save changes"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      <AlertDialog open={removing !== null} onOpenChange={(isOpen) => !isOpen && setRemoving(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle className="font-serif text-xl">Remove this book?</AlertDialogTitle>
            <AlertDialogDescription>
              “{removing?.title}” will be removed from the catalog.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancel</AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                const id = removing?.id ?? "";
                void list.act(() => apiActions.removeBook(id));
              }}
            >
              Remove book
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  );
}
