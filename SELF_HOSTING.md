# Self-hosting Carpoolio

## Coolify with an external PostgreSQL database

The current Compose file connects to an existing database using `DATABASE_URL`.
Use the database's internal address, and connect the application to its Docker
network in Coolify. Both PostgreSQL URLs (`postgres://` or `postgresql://`) and
Npgsql connection strings (`Host=...;Database=...;Username=...;Password=...`)
are supported. URL-encode special characters in URL usernames and passwords.
Common URL options such as `sslmode=require` are preserved.
Paste only the connection value into Coolify's `DATABASE_URL` field; the API
also accepts an accidentally pasted `DATABASE_URL=...` assignment.

The API initializes a fresh external database and applies idempotent schema
upgrades during startup, using the embedded `backend/db/init.sql` schema.
Set the phone keys and dashboard credentials from `.env.example` in Coolify,
and route the domain to the `nginx` service on port 80. After deploying,
`/health` should return `Healthy` and `/api/me` should return JSON `null` for an
anonymous visitor. A 502 response indicates the API or its proxy is unavailable;
inspect the API container logs before changing login settings.

## Earlier standalone stack

Carpoolio now runs as a small four-container stack: the React/TanStack web app,
an ASP.NET Core API, PostgreSQL, and nginx.

```sh
cp .env.example .env
# Set a strong POSTGRES_PASSWORD plus generated PHONE_ENCRYPTION_KEY and PHONE_HASH_KEY values.
docker-compose up -d --build
```

Open <http://localhost:8080>. The API is intentionally exposed only through
nginx at `/api`; the browser and API share the same origin, so identity cookies
remain HttpOnly and no CORS configuration is required.

## GitHub Actions on a self-hosted runner

Create the ignored production env file in the fixed deployment clone. It is not
removed by the workflow's `git reset --hard`:

```sh
cd /Users/Mediafrasor/Code/carpoolio
cp .env.example .env
chmod 600 .env
```

Set strong values for `POSTGRES_PASSWORD`, `PHONE_ENCRYPTION_KEY`, and
`PHONE_HASH_KEY`. Also replace `DASHBOARD_USERNAME` and `DASHBOARD_PASSWORD`;
the password should be unique and can be generated with
`openssl rand -base64 24`. Generate each phone key with:

```sh
openssl rand -base64 32
```

The deploy workflow uses `/Users/Mediafrasor/Code/carpoolio/.env` by default. To
use another location, set the repository Actions variable
`CARPOOLIO_DEPLOY_ENV_FILE` to its absolute path.
The runner account only needs Git, Docker, `docker-compose`, and `curl`; the
.NET build runs inside Docker.

The operational dashboard is available at `/dashboard`. The browser prompts
for the dashboard credentials from `.env`. It shows total and daily users and
carpools, plus the latest 100 API log entries. Logs are retained in the
`api-logs` Docker volume and rotated at 5 MB. Error responses contain a
`traceId` that can be matched against the dashboard logs.

The database schema is created from `backend/db/init.sql` on an empty database
volume. This deployment is intentionally configured as a fresh installation;
there is no legacy-data conversion step. Phone numbers are stored only as an
HMAC-SHA-256 lookup hash and AES-GCM ciphertext from the first inserted row.

If the server already has a discarded Carpoolio volume from an earlier test,
remove it once before the first production deployment:

```sh
docker-compose down -v
```

Do not use that command after production data has been created.

Back up the database with:

```sh
docker-compose exec -T db pg_dump -U carpoolio carpoolio > backup.sql
```

## Private admin page

`/admin` is a read-only overview of totals and the latest 100 users and carpools.
Set `ADMIN_USER_IDS` on the **API** service to a comma-separated list of existing
user UUIDs, then restart the API. An empty value disables access. The Admin button
only appears for those users, and the API enforces the same check on every request.

To identify your own user, open `/api/me` in the browser where you already use
Carpoolio and copy the `id` value. Keep the same browser session: a new identity
creates a different user, even when the name and phone number match. Verify the
user ID from your own session before granting access. Phone numbers are not
verified and must never be used to grant administrative access.

The page does not expose phone numbers, encrypted phone data, or session tokens.
The existing `/dashboard` retains its separate HTTP Basic authentication.
Keep actual admin IDs and credentials in your deployment environment, not Git.
