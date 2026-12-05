import { Link, useNavigate } from "@tanstack/react-router";
import { Mail, MapPin, Menu, MessageCircle, X } from "lucide-react";
import { useState } from "react";

import { useLibrary } from "@/lib/library-store";

const linkClass =
  "rounded-md px-3 py-2 text-sm font-medium text-foreground/80 transition-colors hover:bg-accent hover:text-foreground";
const activeClass = "text-primary underline decoration-gold decoration-2 underline-offset-8";

const FACEBOOK_URL = "https://www.facebook.com/share/1AFZfNHyfN/";
const MAPS_URL = "https://maps.app.goo.gl/buv5quYfdiY1jZNA8";

function NavLinks({ onNavigate }: { onNavigate: () => void }) {
  const { currentUser, ready, logout } = useLibrary();
  const navigate = useNavigate();
  const role = currentUser?.role ?? "visitor";

  const roleLinks = (
    {
      visitor: [
        { to: "/login", label: "Login" },
        { to: "/register", label: "Register" },
      ],
      member: [
        { to: "/my-borrows", label: "My Borrows" },
        { to: "/my-fines", label: "My Fines" },
      ],
      librarian: [{ to: "/dashboard", label: "Dashboard" }],
    } as const
  )[role];

  return (
    <>
      <Link
        to="/"
        className={linkClass}
        activeProps={{ className: activeClass }}
        activeOptions={{ exact: true }}
        onClick={onNavigate}
      >
        Home
      </Link>
      <Link
        to="/catalog"
        className={linkClass}
        activeProps={{ className: activeClass }}
        onClick={onNavigate}
      >
        Catalog
      </Link>
      {ready &&
        roleLinks.map((link) => (
          <Link
            key={link.to}
            to={link.to}
            className={linkClass}
            activeProps={{ className: activeClass }}
            onClick={onNavigate}
          >
            {link.label}
          </Link>
        ))}
      {ready && currentUser && (
        <button
          type="button"
          className={`${linkClass} cursor-pointer text-left`}
          onClick={() => {
            void logout();
            onNavigate();
            void navigate({ to: "/" });
          }}
        >
          Logout
        </button>
      )}
    </>
  );
}

export function SiteHeader() {
  const [open, setOpen] = useState(false);
  const { currentUser, ready } = useLibrary();

  return (
    <header className="border-b bg-card">
      <div className="mx-auto flex max-w-6xl items-center justify-between gap-4 px-4 py-3">
        <Link to="/" className="flex min-w-0 items-center gap-3" onClick={() => setOpen(false)}>
          <img
            src="/images/hurghada-logo.png"
            alt="Hurghada University Logo"
            className="size-10 shrink-0 object-contain"
          />
          <span className="truncate font-serif text-lg font-semibold text-primary">
            Hurghada University Library
          </span>
        </Link>

        <nav aria-label="Main" className="hidden items-center gap-1 md:flex">
          <NavLinks onNavigate={() => setOpen(false)} />
        </nav>

        <button
          type="button"
          className="shrink-0 cursor-pointer rounded-md p-2 hover:bg-accent md:hidden"
          aria-label={open ? "Close menu" : "Open menu"}
          aria-expanded={open}
          onClick={() => setOpen((v) => !v)}
        >
          {open ? <X className="size-5" /> : <Menu className="size-5" />}
        </button>
      </div>

      {open && (
        <nav aria-label="Main" className="flex flex-col border-t px-4 py-2 md:hidden">
          <NavLinks onNavigate={() => setOpen(false)} />
        </nav>
      )}

      {ready && currentUser && (
        <div className="border-t bg-muted/60">
          <p className="mx-auto max-w-6xl px-4 py-1.5 text-xs text-muted-foreground">
            Logged in as <span className="font-medium text-foreground">{currentUser.name}</span> (
            {currentUser.role === "librarian" ? "Librarian" : "Member"})
          </p>
        </div>
      )}
    </header>
  );
}

const socialBtnClass =
  "inline-flex size-9 items-center justify-center rounded-full border border-white/25 bg-white/10 text-white transition-colors";

export function SiteFooter() {
  return (
    <footer className="mt-16 border-t border-white/10 bg-primary text-primary-foreground">
      <div className="mx-auto grid max-w-6xl grid-cols-1 gap-10 px-4 py-12 text-sm md:grid-cols-3">
        {/* Column 1: Logo + Name + Welcome */}
        <div className="space-y-3">
          <div className="flex items-center gap-3">
            <img
              src="/images/hurghada-logo.png"
              alt="Hurghada University Logo"
              className="size-12 shrink-0 object-contain drop-shadow-sm"
            />
            <p className="font-serif text-lg font-semibold text-white">
              Hurghada University Library
            </p>
          </div>
          <p className="leading-relaxed text-white/80">
            Welcome to the official digital library of Hurghada University. Search our Arabic and
            English collections, borrow and renew books, join reservation waiting lists, and manage
            your academic reading in one place.
          </p>
        </div>

        {/* Column 2: Follow Us */}
        <div>
          <p className="font-serif text-base font-semibold text-white">Follow Us</p>
          <p className="mt-2 text-white/80">
            Stay connected with university library news and announcements.
          </p>
          <div className="mt-4 flex flex-wrap items-center gap-2.5">
            {/* Facebook (active link in new tab) */}
            <a
              href={FACEBOOK_URL}
              target="_blank"
              rel="noopener noreferrer"
              aria-label="Facebook"
              title="Facebook"
              className={`${socialBtnClass} hover:border-white hover:bg-white hover:text-primary`}
            >
              <svg className="size-4 fill-current" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M13.5 21v-8.2h2.8l.4-3.2h-3.2V7.5c0-.9.3-1.6 1.6-1.6h1.7V3.1c-.3 0-1.3-.1-2.5-.1-2.5 0-4.1 1.5-4.1 4.2v2.4H7.5v3.2h2.7V21h3.3z" />
              </svg>
            </a>

            {/* Instagram (visual only) */}
            <span aria-label="Instagram" title="Instagram" className={`${socialBtnClass} cursor-default opacity-75`}>
              <svg className="size-4 fill-none stroke-current" strokeWidth="2" viewBox="0 0 24 24" aria-hidden="true">
                <rect x="3" y="3" width="18" height="18" rx="5" />
                <circle cx="12" cy="12" r="4" />
                <circle cx="17.5" cy="6.5" r="1" fill="currentColor" stroke="none" />
              </svg>
            </span>

            {/* X / Twitter (visual only) */}
            <span aria-label="X (Twitter)" title="X (Twitter)" className={`${socialBtnClass} cursor-default opacity-75`}>
              <svg className="size-4 fill-current" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M18.244 2.25h3.308l-7.227 8.26 8.502 11.24H16.17l-5.214-6.817L4.99 21.75H1.68l7.73-8.835L1.254 2.25H8.08l4.713 6.231zm-1.161 17.52h1.833L7.084 4.126H5.117z" />
              </svg>
            </span>

            {/* LinkedIn (visual only) */}
            <span aria-label="LinkedIn" title="LinkedIn" className={`${socialBtnClass} cursor-default opacity-75`}>
              <svg className="size-4 fill-current" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M6.94 8.5H3.56V19.5H6.94V8.5ZM5.25 3.5A1.97 1.97 0 1 0 5.25 7.44A1.97 1.97 0 1 0 5.25 3.5ZM20.44 13.02C20.44 9.88 18.76 8.22 16.22 8.22C14.42 8.22 13.5 9.21 13.02 9.95V8.5H9.65C9.7 9.48 9.65 19.5 9.65 19.5H13.02V13.36C13.02 13.02 13.05 12.69 13.15 12.45C13.42 11.79 14.03 11.1 15.07 11.1C16.43 11.1 17.07 12.14 17.07 13.66V19.5H20.44V13.02Z" />
              </svg>
            </span>

            {/* YouTube (visual only) */}
            <span aria-label="YouTube" title="YouTube" className={`${socialBtnClass} cursor-default opacity-75`}>
              <svg className="size-4 fill-current" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M21.58 7.19a2.5 2.5 0 0 0-1.76-1.77C18.25 5 12 5 12 5s-6.25 0-7.82.42a2.5 2.5 0 0 0-1.76 1.77C2 8.77 2 12 2 12s0 3.23.42 4.81a2.5 2.5 0 0 0 1.76 1.77C5.75 19 12 19 12 19s6.25 0 7.82-.42a2.5 2.5 0 0 0 1.76-1.77C22 15.23 22 12 22 12s0-3.23-.42-4.81ZM10 15V9l5.2 3L10 15Z" />
              </svg>
            </span>
          </div>
        </div>

        {/* Column 3: Contact Us */}
        <div>
          <p className="font-serif text-base font-semibold text-white">Contact Us</p>
          <ul className="mt-3 space-y-3 text-white/80">
            <li className="flex items-start gap-2.5">
              <MapPin className="mt-0.5 size-4 shrink-0 text-amber-200" aria-hidden="true" />
              <a
                href={MAPS_URL}
                target="_blank"
                rel="noopener noreferrer"
                className="underline underline-offset-4 transition-colors hover:text-white"
              >
                South Valley University Hurghada Branch
              </a>
            </li>
            <li className="flex items-center gap-2.5">
              <MessageCircle className="size-4 shrink-0 text-amber-200" aria-hidden="true" />
              <span>+20 100 000 0000</span>
            </li>
            <li className="flex items-center gap-2.5">
              <Mail className="size-4 shrink-0 text-amber-200" aria-hidden="true" />
              <span>info@example.com</span>
            </li>
          </ul>
        </div>
      </div>

      <div className="border-t border-white/15 bg-black/15">
        <p className="mx-auto max-w-6xl px-4 py-4 text-center text-xs text-white/75">
          © {new Date().getFullYear()} Hurghada University Library. All rights reserved.
        </p>
      </div>
    </footer>
  );
}
