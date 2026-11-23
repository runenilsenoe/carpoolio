import { createFileRoute, Link, useRouter } from "@tanstack/react-router";
import { ArrowLeft, RefreshCw } from "lucide-react";
import { getAdminOverview } from "@/lib/api";
import { Button } from "@/components/ui/button";
import { usePreferences } from "@/components/Preferences";

export const Route = createFileRoute("/admin")({
  loader: () => getAdminOverview(),
  staleTime: 0,
  gcTime: 0,
  headers: () => ({ "Cache-Control": "private, no-store" }),
  head: () => ({
    meta: [
      { title: "Admin · Carpoolio" },
      { name: "robots", content: "noindex,nofollow" },
    ],
  }),
  component: AdminPage,
  errorComponent: AdminError,
});

function AdminError() {
  const { t } = usePreferences();
  return (
    <main className="mx-auto max-w-md px-6 py-16">
      <h1 className="font-display text-3xl">{t("Admin unavailable")}</h1>
      <p className="mt-4 text-muted-foreground">
        {t(
          "This page requires an authorised admin session. If you have access, try refreshing.",
        )}
      </p>
      <Button asChild className="mt-6">
        <Link to="/">{t("Go home")}</Link>
      </Button>
    </main>
  );
}

function AdminPage() {
  const data = Route.useLoaderData();
  const router = useRouter();
  const { t, language } = usePreferences();
  const date = (value: string) =>
    new Intl.DateTimeFormat(language === "nb" ? "nb-NO" : "en-GB", {
      dateStyle: "medium",
      timeZone: "Europe/Oslo",
    }).format(new Date(value));
  const stats = [
    [t("Users"), data.totalUsers],
    [t("Carpools"), data.totalEvents],
    [t("Cars"), data.totalCars],
    [t("Passenger bookings"), data.totalPassengers],
  ];
  const cell = "px-4 py-3 text-left align-top";
  return (
    <main className="mx-auto max-w-5xl space-y-8 px-6 py-8">
      <Link
        to="/"
        className="inline-flex items-center gap-2 text-sm text-muted-foreground"
      >
        <ArrowLeft className="size-4" aria-hidden /> Carpoolio
      </Link>
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="font-display text-4xl">Admin</h1>
          <p className="mt-3 text-muted-foreground">
            {t("Read-only overview of users and carpools.")}
          </p>
        </div>
        <Button variant="outline" onClick={() => router.invalidate()}>
          <RefreshCw className="size-4" aria-hidden /> {t("Refresh")}
        </Button>
      </header>
      <section
        aria-label={t("Totals")}
        className="grid grid-cols-2 gap-4 sm:grid-cols-4"
      >
        {stats.map(([label, value]) => (
          <div
            key={label}
            className="rounded-2xl border border-border bg-card p-5"
          >
            <p className="text-sm text-muted-foreground">{label}</p>
            <p className="mt-2 text-3xl font-semibold">{value}</p>
          </div>
        ))}
      </section>
      <section>
        <h2 className="mb-3 text-xl font-semibold">{t("Latest 100 users")}</h2>
        <div className="overflow-x-auto rounded-2xl border border-border bg-card">
          <table className="w-full text-sm">
            <thead className="bg-muted">
              <tr>
                {["Name", "Created", "Carpools", "Cars"].map((label) => (
                  <th key={label} className={cell}>
                    {t(label)}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {data.users.map((user) => (
                <tr key={user.id}>
                  <td className={cell}>
                    <p className="font-medium">{user.username}</p>
                    <p className="mt-1 text-xs text-muted-foreground">
                      {user.id}
                    </p>
                  </td>
                  <td className={cell}>{date(user.createdAt)}</td>
                  <td className={cell}>{user.eventCount}</td>
                  <td className={cell}>{user.carCount}</td>
                </tr>
              ))}
              {!data.users.length && (
                <tr>
                  <td colSpan={4} className={cell}>
                    {t("No users yet.")}
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>
      <section>
        <h2 className="mb-3 text-xl font-semibold">
          {t("Latest 100 carpools")}
        </h2>
        <div className="overflow-x-auto rounded-2xl border border-border bg-card">
          <table className="w-full text-sm">
            <thead className="bg-muted">
              <tr>
                {[
                  "Carpool",
                  "Date",
                  "Organiser",
                  "Cars",
                  "Passenger bookings",
                ].map((label) => (
                  <th key={label} className={cell}>
                    {t(label)}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {data.events.map((event) => (
                <tr key={event.id}>
                  <td className={cell}>
                    <Link
                      to="/e/$code"
                      params={{ code: event.shareCode }}
                      className="font-medium text-primary underline underline-offset-4"
                    >
                      {event.name}
                    </Link>
                    <p className="mt-1 text-muted-foreground">
                      {event.destination ?? "—"}
                    </p>
                  </td>
                  <td className={cell}>{date(event.date)}</td>
                  <td className={cell}>{event.creatorName}</td>
                  <td className={cell}>{event.carCount}</td>
                  <td className={cell}>{event.passengerCount}</td>
                </tr>
              ))}
              {!data.events.length && (
                <tr>
                  <td colSpan={5} className={cell}>
                    {t("No carpools yet.")}
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>
    </main>
  );
}
