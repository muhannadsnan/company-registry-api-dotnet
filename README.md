# company-registry-api-dotnet

[![CI/CD](https://github.com/muhannadsnan/company-registry-api-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/muhannadsnan/company-registry-api-dotnet/actions/workflows/ci.yml)

An ASP.NET Core API over Norwegian company data. It imports companies and their roles from
[Brønnøysundregistrene](https://data.brreg.no/enhetsregisteret/api/dokumentasjon/no/index.html) into
PostgreSQL in the background, and serves them through a search API protected by JWT tokens.

**Live:** [company-registry-api-dotnet-latest.onrender.com](https://company-registry-api-dotnet-latest.onrender.com) ·
[API docs](https://company-registry-api-dotnet-latest.onrender.com/docs) ·
[How it was built](https://company-registry-api-dotnet-latest.onrender.com/project)

.NET 10 · ASP.NET Core minimal APIs · EF Core · PostgreSQL · xUnit · Testcontainers · RabbitMQ (optional) ·
React + TypeScript · Docker · GitHub Actions

## How it was built

I built this API ([`practice3/`](practice3)) step by step to learn .NET, in practice and in theory. An AI
assistant was my tutor: for each step it explained one concept and gave me the code. I typed it in myself,
ran it, checked it with tests, and wrote down why each part is there, so I can explain all of it.
The notes are in [My Learning](My%20Learning/PRACTICE3-NOTES.md).

The first version, which AI agents mostly wrote on their own, and my earlier rebuilds are in
[`practices/`](practices).

## What it does

- Imports the AS and ASA companies in Horten and Tønsberg (about 7,000) and their roles (about 26,000).
- `POST /api/imports` answers 202 at once; a background worker runs the import from a queue: in memory by
  default, or RabbitMQ with one config switch.
- The import is an upsert: new companies are added and changed ones updated, so running it twice changes nothing.
- Search companies by name, look one up by organisation number (MOD11-checked), list its roles, and search
  people with the companies they hold roles in. People show their birth year only.
- A company is cached in memory for 2 hours, so repeated reads skip the database.
- Admins can keep a note on a company. A save based on an old read gets 409 instead of overwriting someone
  else's (optimistic concurrency with Postgres's row version, `xmin`).
- JWT login with two scopes: `companies.read` and `companies.import`. Every endpoint needs a login unless
  it says otherwise.
- One trace id per request, in every log line and in the response, carried into the background import.
- Errors are ProblemDetails: 400 for bad input, 404, 409, and a 500 with the trace id and no internals.

## Endpoints

| Method | Path | What | Who |
|---|---|---|---|
| POST | `/api/auth/login` | Log in, get a token | Anyone |
| GET | `/api/companies?name=&orgForm=&page=&pageSize=` | Search companies | Reader |
| GET | `/api/companies/{orgnr}` | One company | Anyone |
| GET | `/api/companies/{orgnr}/roles` | Its roles | Reader |
| GET | `/api/companies/{orgnr}/note` | Its note and the note's version | Reader |
| PUT | `/api/companies/{orgnr}/note` | Save the note (409 if someone saved first) | Importer |
| GET | `/api/persons?name=` | People and their roles | Reader |
| POST | `/api/imports` | Start an import (202, or 409 if one is running) | Importer |
| GET | `/api/imports`, `/api/imports/{id}` | Import runs and their results | Importer |
| GET | `/health` | The app and its database are up | Anyone |

Try it with the public, read-only demo account:

```bash
BASE=https://company-registry-api-dotnet-latest.onrender.com
TOKEN=$(curl -s $BASE/api/auth/login -H 'Content-Type: application/json' \
  -d '{"username":"demo-reader","password":"read-only-demo"}' | jq -r .token)
curl -s "$BASE/api/companies?name=horten&pageSize=5" -H "Authorization: Bearer $TOKEN"
```

The site runs on Render's free plan with a free Neon Postgres. After 15 minutes without traffic it sleeps,
so the first request can take up to a minute.

## Run it

You need Docker and the .NET 10 SDK.

```bash
docker compose up -d db                          # Postgres on localhost:5433
cd practice3/Practice3.Api
dotnet user-secrets set Jwt:SigningKey "$(openssl rand -base64 48)"
Database__MigrateOnStartup=true Seed__AdminPassword=choose-one dotnet run   # http://localhost:5030
```

With `Database__MigrateOnStartup=true` the app creates the database and the `admin` user on start. Log in as
`admin`, `POST /api/imports`, and the data arrives in about a minute. The API reference is at
http://localhost:5030/docs.

Tests: `dotnet test practice3/Practice3.slnx` (Docker must be running; each run starts a throwaway Postgres).

The frontend in [`web/`](web) is my React + TypeScript app from practice2 (Tailwind CSS, a layout route, a login
form with a one-click demo account, and an Imports page for `admin`), adapted to this API. In development it runs
with `npm run dev` and proxies `/api` to http://localhost:5030.

## CI/CD

GitHub Actions on every push: format check, vulnerable-package scan, build with warnings as errors, a check
for missing migrations, and all tests; the frontend is linted, audited and built. On `main`, if all of that
passes, a Docker image is pushed to GitHub Container Registry and Render deploys that exact image.
The image serves the API and the built React app from one origin.

## Layout

```
practice3/Practice3.Api/
  Program.cs          services and the middleware pipeline
  Endpoints/          companies, persons, imports, auth (minimal API route groups)
  Contracts/          request and response records
  Data/               entities, AppDbContext, EF configurations, migrations, the user seeder
  Domain/             the organisation number check (MOD11)
  Import/             the importers, the in-memory queue and worker; RabbitMq/ for the RabbitMQ version
  Brreg/              the typed HttpClient for Brønnøysundregistrene
  Auth/               JWT options, the token service, scopes
  Errors/             the 409 for a concurrency conflict (an IExceptionHandler)
practice3/Practice3.Tests/   unit and integration tests
web/                  React + TypeScript frontend
practices/            earlier versions, kept for reference
My Learning/          my notes for each step
```
