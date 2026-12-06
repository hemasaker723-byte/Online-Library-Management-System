export const API_BASE =
  (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
  "http://localhost:5000";
const TOKEN_KEY = "hurghada-auth-token";

export function getStoredToken(): string | null {
  if (typeof window === "undefined") return null;
  return window.localStorage.getItem(TOKEN_KEY) ?? window.localStorage.getItem("northgate-auth-token");
}

export function setStoredToken(token: string | null): void {
  if (typeof window === "undefined") return;
  window.localStorage.removeItem("northgate-auth-token");
  if (token) {
    window.localStorage.setItem(TOKEN_KEY, token);
  } else {
    window.localStorage.removeItem(TOKEN_KEY);
  }
}

export interface ApiActionResult<T = unknown> {
  ok: boolean;
  data?: T;
  message?: string;
  reason?: string;
}

export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers = new Headers(init.headers);
  const isFormData = typeof FormData !== "undefined" && init.body instanceof FormData;
  if (!isFormData && !headers.has("Content-Type") && init.body) {
    headers.set("Content-Type", "application/json");
  }
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const res = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers,
  });

  const refreshed = res.headers.get("X-Refreshed-Token");
  if (refreshed) {
    setStoredToken(refreshed);
  }

  if (res.status === 401) {
    setStoredToken(null);
  }

  const text = await res.text();
  const json = text ? JSON.parse(text) : null;

  if (!res.ok) {
    const reason = json?.reason || json?.title || `Request failed (${res.status})`;
    throw new Error(reason);
  }

  return json as T;
}

export interface BookPayload {
  title: string;
  author: string;
  isbn: string;
  category: string;
  language: string;
  year: number;
  coverImageUrl?: string | null;
}

export const olmsApi = {
  searchBooks: (params?: { q?: string; category?: string; language?: string; year?: number; availability?: string }) => {
    const sp = new URLSearchParams();
    if (params?.q) sp.set("q", params.q);
    if (params?.category) sp.set("category", params.category);
    if (params?.language) sp.set("language", params.language);
    if (params?.year) sp.set("year", String(params.year));
    if (params?.availability) sp.set("availability", params.availability);
    const qs = sp.toString();
    return apiRequest<any[]>(`/api/books${qs ? `?${qs}` : ""}`);
  },
  getBook: (id: string) => apiRequest<any>(`/api/books/${id}`),
  addBook: (body: BookPayload) =>
    apiRequest<ApiActionResult>("/api/books", { method: "POST", body: JSON.stringify(body) }),
  updateBook: (id: string, body: BookPayload) =>
    apiRequest<ApiActionResult>(`/api/books/${id}`, { method: "PUT", body: JSON.stringify(body) }),
  deleteBook: (id: string) => apiRequest<ApiActionResult>(`/api/books/${id}`, { method: "DELETE" }),
  uploadBookCover: (file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    return apiRequest<ApiActionResult<{ url: string }>>("/api/books/upload-cover", {
      method: "POST",
      body: formData,
    });
  },

  register: (body: { name: string; universityId: string; password: string }) =>
    apiRequest<ApiActionResult<{ token: string; user: any }>>("/api/auth/register", { method: "POST", body: JSON.stringify(body) }),
  login: (body: { universityId: string; password: string }) =>
    apiRequest<ApiActionResult<{ token: string; user: any }>>("/api/auth/login", { method: "POST", body: JSON.stringify(body) }),
  logout: () => apiRequest<ApiActionResult>("/api/auth/logout", { method: "POST" }),
  me: () => apiRequest<any>("/api/auth/me"),
  getMembers: () => apiRequest<any[]>("/api/members"),
  updateMemberMembershipType: (memberId: string, membershipTypeId: string) =>
    apiRequest<ApiActionResult>(`/api/members/${memberId}/membership-type`, { method: "PUT", body: JSON.stringify({ membershipTypeId }) }),

  getMyLoans: () => apiRequest<any[]>("/api/loans/my"),
  getActiveLoans: () => apiRequest<any[]>("/api/loans/active"),
  issueBook: (bookId: string, memberId: string) =>
    apiRequest<ApiActionResult>("/api/loans/issue", { method: "POST", body: JSON.stringify({ bookId, memberId }) }),
  borrowBook: (bookId: string) =>
    apiRequest<ApiActionResult>("/api/loans/borrow", { method: "POST", body: JSON.stringify({ bookId }) }),
  returnBook: (loanId: string) =>
    apiRequest<ApiActionResult>(`/api/loans/${loanId}/return`, { method: "POST" }),
  renewLoan: (loanId: string) =>
    apiRequest<ApiActionResult>(`/api/loans/${loanId}/renew`, { method: "POST" }),

  reserveBook: (bookId: string) =>
    apiRequest<ApiActionResult>("/api/reservations", { method: "POST", body: JSON.stringify({ bookId }) }),
  getMyReservations: () => apiRequest<any[]>("/api/reservations/my"),
  getBookQueue: (bookId: string) => apiRequest<any[]>(`/api/books/${bookId}/reservations`),
  getMyNotifications: () => apiRequest<any[]>("/api/notifications/my"),
  markNotificationRead: (id: string) =>
    apiRequest<ApiActionResult>(`/api/notifications/${id}/read`, { method: "PUT" }),

  getMyFines: () => apiRequest<any[]>("/api/fines/my"),
  getUnpaidFines: (memberId?: string) =>
    apiRequest<any[]>(`/api/fines/unpaid${memberId ? `?memberId=${encodeURIComponent(memberId)}` : ""}`),
  recordFinePayment: (fineId: string) =>
    apiRequest<ApiActionResult>(`/api/fines/${fineId}/pay`, { method: "POST" }),

  getPolicies: () => apiRequest<any[]>("/api/policies"),
  updatePolicy: (id: string, body: { borrowingLimit: number; loanPeriodDays: number; fineRatePerDay: number }) =>
    apiRequest<ApiActionResult>(`/api/policies/${id}`, { method: "PUT", body: JSON.stringify(body) }),
  getValidIds: () => apiRequest<any[]>("/api/valid-ids"),
  addValidId: (body: { universityId: string; studentName: string }) =>
    apiRequest<ApiActionResult>("/api/valid-ids", { method: "POST", body: JSON.stringify(body) }),
  addValidIdsBulk: (items: { universityId: string; studentName: string }[]) =>
    apiRequest<ApiActionResult>("/api/valid-ids/bulk", { method: "POST", body: JSON.stringify({ items }) }),
  removeValidId: (universityId: string) =>
    apiRequest<ApiActionResult>(`/api/valid-ids/${encodeURIComponent(universityId)}`, { method: "DELETE" }),
};
