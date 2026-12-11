# Walk me through practice3

The answer to an interviewer's first question, "tell me about your project", in plain words. Read the
short version aloud until it feels natural; the rest is for follow-up questions.
Details for each part are in [PRACTICE3-NOTES.md](PRACTICE3-NOTES.md).

## The 30-second version

"It's an ASP.NET Core API with minimal APIs, on Postgres through EF Core. It imports public company data
from Brønnøysundregistrene, the AS and ASA companies in Horten and Tønsberg (about 7,000) and their roles,
and lets you search companies and people. The import runs in the background behind a queue: in memory by
default, or RabbitMQ with a config switch. It has JWT login with two permission levels, one trace id per request
in every log line, and integration tests on a real Postgres in Docker."

## The 2-minute version: six parts

1. **The API.** Minimal APIs: each route maps to a function, grouped by prefix (`/api/companies`,
   `/api/persons`, `/api/imports`). Errors come back as ProblemDetails, the standard JSON error format:
   400 for bad input, 404 when nothing is found, 409 for a conflict. Any unexpected error goes to one global
   exception handler: a 500 with the trace id and no internals. A company is cached in memory for 2 hours.
2. **The database.** EF Core with code-first migrations on Postgres. Companies, persons and roles. A role
   links a person to a company, with a unique index and a check constraint, so the database protects the
   data, not only the code. Admins can keep a note on a company, with optimistic concurrency: a save based
   on an old read gets 409 instead of overwriting someone else's save.
3. **The import.** `POST /api/imports` saves a run and answers 202 at once; a second POST while one is
   running gets 409. A background service fetches the companies page by page with a typed `HttpClient`, with
   retries on network errors. It validates each organisation number and **upserts**: it inserts new
   companies and updates changed ones, so importing twice changes nothing. Then it imports the roles.
4. **The queue.** The endpoint only puts the run's id on a queue (`IImportQueue`), so the request never waits
   for the import. One switch in the config chooses between an in-memory queue and RabbitMQ. With RabbitMQ, the
   message is acknowledged only after the import, so a run cut short by a restart starts again.
5. **Security.** `POST /api/auth/login` returns a JWT. A reader can search; only an importer can start
   imports. Not logged in → 401; logged in without the right permission → 403. Everything requires a login
   unless it says otherwise.
6. **Tests and logs.** Unit tests for the organisation-number check, and integration tests that start the
   real API in memory (`WebApplicationFactory`) on a throwaway Postgres in Docker (Testcontainers), with a
   fake Brreg, so the tests never touch the network. Every log line carries the request's trace id, and
   the background import continues the same trace.

## Likely follow-up questions

- **"Why minimal APIs and not controllers?"** Less ceremony for a small API, and it's where .NET is going.
  I've built the same API with controllers too, so I know both.
- **"Why a queue? Why not run the import in the request?"** It takes about a minute. The request answers
  202 at once, and the client checks `GET /api/imports/{id}` for the result.
- **"What if RabbitMQ delivers a message twice?"** The import is an upsert, so a second run changes nothing.
- **"How does the background service use the database?"** It's a singleton, and a `DbContext` is scoped,
  so it creates a scope for each run and gets a fresh `DbContext` from it.
- **"How do you test it?"** Against a real Postgres in Docker, not an in-memory fake, so the SQL, the
  constraints and the migrations are tested too.
- **"How do you cache?"** Cache-aside with `IMemoryCache`: look in memory, on a miss read the database
  and keep the result for 2 hours. "Not found" isn't cached. The price is stale data until it expires.
- **"What if two people save the same row?"** Optimistic concurrency. The row's version (`xmin` in
  Postgres, `rowversion` in SQL Server) goes out with the data and comes back with the save; EF puts it in
  the UPDATE's WHERE. If no row matches, EF throws `DbUpdateConcurrencyException`, and an
  `IExceptionHandler` turns it into a 409. The client reads again and retries.
- **"What would you add for production?"** Retries and a dead-letter queue for failed messages, clearing
  a company's cache entry when an import changes it, and a shared cache like Redis when there's more than
  one server.

## Say it honestly

- It runs live as a demo on Render's free plan, with a free Neon Postgres. It's a demo, not a production
  system with real users.
- How it was made: "I built it step by step, as a guided practice project, to learn minimal APIs, EF Core
  and messaging in .NET."
