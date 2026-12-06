import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from "react";
import type { ReactNode } from "react";

import type { LibraryData, User } from "@/data/mock-data";
import { todayIso } from "@/lib/dates";
import { getStoredToken, olmsApi, setStoredToken, type BookPayload } from "@/lib/api-client";

export type ActionResult = { ok: true; message: string } | { ok: false; reason: string };
type LoginResult = { ok: true; user: User } | { ok: false; reason: string };

const EMPTY_DATA: LibraryData = {
  membershipTypes: [],
  users: [],
  books: [],
  loans: [],
  reservations: [],
  fines: [],
  notifications: [],
  validIds: [],
};

let globalRefresh: (() => Promise<void>) | null = null;

async function execAndRefresh(fn: () => Promise<{ message?: string }>): Promise<ActionResult> {
  try {
    const res = await fn();
    if (globalRefresh) await globalRefresh();
    return { ok: true, message: res?.message || "Done." };
  } catch (err) {
    const reason = err instanceof Error ? err.message : "Something went wrong. Please try again.";
    return { ok: false, reason };
  }
}

export const apiActions = {
  reserveBook: (bookId: string) => execAndRefresh(() => olmsApi.reserveBook(bookId)),
  renewLoan: (loanId: string) => execAndRefresh(() => olmsApi.renewLoan(loanId)),
  markNotificationRead: (id: string) => execAndRefresh(() => olmsApi.markNotificationRead(id)),
  addBook: (input: BookPayload) => execAndRefresh(() => olmsApi.addBook(input)),
  updateBook: (id: string, input: BookPayload) => execAndRefresh(() => olmsApi.updateBook(id, input)),
  removeBook: (id: string) => execAndRefresh(() => olmsApi.deleteBook(id)),
  issueBook: (bookId: string, memberId: string) => execAndRefresh(() => olmsApi.issueBook(bookId, memberId)),
  borrowBook: (bookId: string) => execAndRefresh(() => olmsApi.borrowBook(bookId)),
  returnBook: (loanId: string) => execAndRefresh(() => olmsApi.returnBook(loanId)),
  recordFinePayment: (fineId: string) => execAndRefresh(() => olmsApi.recordFinePayment(fineId)),
  updatePolicy: (id: string, input: { borrowingLimit: number; loanPeriodDays: number; fineRatePerDay: number }) =>
    execAndRefresh(() => olmsApi.updatePolicy(id, input)),
  addValidIds: (items: { universityId: string; studentName: string }[]) =>
    execAndRefresh(() => (items.length === 1 ? olmsApi.addValidId(items[0]) : olmsApi.addValidIdsBulk(items))),
  removeValidId: (universityId: string) => execAndRefresh(() => olmsApi.removeValidId(universityId)),
  updateMemberMembershipType: (memberId: string, membershipTypeId: string) =>
    execAndRefresh(() => olmsApi.updateMemberMembershipType(memberId, membershipTypeId)),
};

interface LibraryContextValue {
  data: LibraryData;
  today: string;
  currentUser: User | null;
  ready: boolean;
  login: (universityId: string, password: string) => Promise<LoginResult>;
  register: (input: { name: string; universityId: string; password: string }) => Promise<LoginResult>;
  logout: () => Promise<void>;
  refresh: () => Promise<void>;
  run: (action: () => Promise<ActionResult> | ActionResult) => Promise<ActionResult>;
}

const LibraryContext = createContext<LibraryContextValue | null>(null);

function mapUser(u: any): User {
  return {
    id: u.id,
    name: u.name,
    universityId: u.universityId,
    password: "",
    role: u.role === "librarian" ? "librarian" : "member",
    membershipTypeId: u.membershipTypeId ?? null,
    createdDate: u.createdDate,
  };
}

export function LibraryProvider({ children }: { children: ReactNode }) {
  const [today] = useState(todayIso);
  const [data, setData] = useState<LibraryData>(EMPTY_DATA);
  const [currentUser, setCurrentUser] = useState<User | null>(null);
  const [ready, setReady] = useState(false);
  const currentUserRef = useRef<User | null>(null);

  const loadDataForUser = useCallback(async (user: User | null) => {
    try {
      const books = await olmsApi.searchBooks();
      if (!user) {
        setData({ ...EMPTY_DATA, books });
        return;
      }

      if (user.role === "member") {
        const [membershipTypes, loans, reservations, fines, notifications] = await Promise.all([
          olmsApi.getPolicies(),
          olmsApi.getMyLoans(),
          olmsApi.getMyReservations(),
          olmsApi.getMyFines(),
          olmsApi.getMyNotifications(),
        ]);
        setData({
          membershipTypes,
          users: [user],
          books,
          loans,
          reservations,
          fines,
          notifications,
          validIds: [],
        });
      } else {
        const [membershipTypes, members, loans, fines, validIds] = await Promise.all([
          olmsApi.getPolicies(),
          olmsApi.getMembers(),
          olmsApi.getActiveLoans(),
          olmsApi.getUnpaidFines(),
          olmsApi.getValidIds(),
        ]);
        setData({
          membershipTypes,
          users: [user, ...members.map(mapUser)],
          books,
          loans,
          reservations: [],
          fines,
          notifications: [],
          validIds,
        });
      }
    } catch (err) {
      console.error("Failed to load library data from backend:", err);
    }
  }, []);

  const refresh = useCallback(async () => {
    await loadDataForUser(currentUserRef.current);
  }, [loadDataForUser]);

  useEffect(() => {
    globalRefresh = refresh;
    return () => {
      if (globalRefresh === refresh) globalRefresh = null;
    };
  }, [refresh]);

  useEffect(() => {
    let active = true;
    (async () => {
      let restoredUser: User | null = null;
      if (getStoredToken()) {
        try {
          const me = await olmsApi.me();
          restoredUser = mapUser(me);
        } catch {
          setStoredToken(null);
        }
      }
      if (!active) return;
      currentUserRef.current = restoredUser;
      setCurrentUser(restoredUser);
      await loadDataForUser(restoredUser);
      if (active) setReady(true);
    })();
    return () => {
      active = false;
    };
  }, [loadDataForUser]);

  const value = useMemo<LibraryContextValue>(() => {
    return {
      data,
      today,
      ready,
      currentUser,
      refresh,
      login: async (universityId, password) => {
        try {
          const res = await olmsApi.login({ universityId, password });
          if (!res.ok || !res.data) {
            return { ok: false, reason: res.reason || "Invalid university ID or password." };
          }
          setStoredToken(res.data.token);
          const user = mapUser(res.data.user);
          currentUserRef.current = user;
          setCurrentUser(user);
          await loadDataForUser(user);
          return { ok: true, user };
        } catch (err) {
          return { ok: false, reason: err instanceof Error ? err.message : "Invalid university ID or password." };
        }
      },
      register: async (input) => {
        try {
          const res = await olmsApi.register(input);
          if (!res.ok || !res.data) {
            return { ok: false, reason: res.reason || "Registration failed." };
          }
          setStoredToken(res.data.token);
          const user = mapUser(res.data.user);
          currentUserRef.current = user;
          setCurrentUser(user);
          await loadDataForUser(user);
          return { ok: true, user };
        } catch (err) {
          return { ok: false, reason: err instanceof Error ? err.message : "Registration failed." };
        }
      },
      logout: async () => {
        try {
          if (getStoredToken()) await olmsApi.logout();
        } catch {
          // ignore logout network errors
        }
        setStoredToken(null);
        currentUserRef.current = null;
        setCurrentUser(null);
        await loadDataForUser(null);
      },
      run: async (action) => await action(),
    };
  }, [data, today, ready, currentUser, refresh, loadDataForUser]);

  return <LibraryContext.Provider value={value}>{children}</LibraryContext.Provider>;
}

export function useLibrary(): LibraryContextValue {
  const value = useContext(LibraryContext);
  if (!value) throw new Error("useLibrary must be used inside LibraryProvider");
  return value;
}

export function useAction() {
  const [result, setResult] = useState<ActionResult | null>(null);
  const act = async (action: () => Promise<ActionResult> | ActionResult): Promise<ActionResult> => {
    const next = await action();
    setResult(next);
    return next;
  };
  return { result, act, clear: () => setResult(null) };
}
