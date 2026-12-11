import { TW } from '../tw'

const REPO = 'https://github.com/muhannadsnan/company-registry-api-dotnet'

type Endpoint = { method: 'GET' | 'POST' | 'PUT'; path: string; what: string; access: string }

const endpoints: Endpoint[] = [
    { method: 'POST', path: '/api/auth/login', what: 'Log in and get a token', access: 'anyone' },
    { method: 'GET', path: '/api/companies?name=', what: 'Search companies, page by page', access: 'reader' },
    { method: 'GET', path: '/api/companies/{orgnr}', what: 'One company', access: 'anyone' },
    { method: 'GET', path: '/api/companies/{orgnr}/roles', what: 'Its CEO, board and other roles', access: 'reader' },
    {
        method: 'GET',
        path: '/api/companies/{orgnr}/note',
        what: "An admin's note on the company, with its version",
        access: 'reader',
    },
    {
        method: 'PUT',
        path: '/api/companies/{orgnr}/note',
        what: 'Save the note: 409 if someone else saved first',
        access: 'importer',
    },
    {
        method: 'GET',
        path: '/api/persons?name=',
        what: 'People and the companies they hold roles in',
        access: 'reader',
    },
    {
        method: 'POST',
        path: '/api/imports',
        what: 'Start an import: 202 at once, 409 if one is running',
        access: 'importer',
    },
    { method: 'GET', path: '/api/imports', what: 'The latest imports and their results', access: 'importer' },
    { method: 'GET', path: '/health', what: 'Is the app up, and does the database answer?', access: 'anyone' },
]

const principles = [
    '**Minimal APIs** with route groups and typed results',
    '**Dependency injection**, and choosing the right lifetime: singleton, scoped or transient',
    'Configuration with the **options pattern**, validated at startup; secrets outside git',
    '**EF Core** code-first with **migrations**, projections and AsNoTracking for reads',
    'Rules in the database too: a **unique index** and a **check constraint**',
    '**Optimistic concurrency**: a row version (xmin), so a save based on an old read gets 409 instead of overwriting',
    '**Caching** with IMemoryCache (cache-aside), and keeping edited data out of the cache',
    'An **upsert** import, so running it twice changes nothing',
    'A **background service** reading a **queue**: a Channel in memory, or RabbitMQ',
    'A **typed HttpClient** with retries for the Brønnøysund API',
    '**JWT** bearer tokens, a **policy per scope**, and secure by default (every endpoint needs a login unless it says otherwise)',
    '**Hashed passwords** (PBKDF2)',
    '**Validation** and **ProblemDetails** errors, and a **global exception handler** that hides internals',
    '**Structured logs** with one **trace id** per request, carried into the background import',
    '**Integration tests** on a real Postgres in Docker (**Testcontainers**), with a fake Brreg',
    '**Health checks**, **OpenAPI** docs, **Docker**, and **CI/CD** with GitHub Actions',
]

const frontendPrinciples = [
    '**React 19** with **TypeScript**, built with Vite',
    '**Components** with props and state; **effects** that load data, with cleanup',
    'A **typed API client**: TypeScript types that mirror the C# records',
    'One **fetch wrapper** that adds the token and turns error responses into errors with their status',
    '**react-router**: a layout route, guarded pages, and the search kept in the URL',
    'Login with a **JWT**, the session in a **React context**, and a logout when the token expires or a 401 comes back',
    '**Polling** a background import until it finishes',
    '**Optimistic concurrency** in the UI: on a 409 the note shows the other save and keeps yours',
    '**Tailwind CSS** with shared class sets; **ESLint** and **Prettier**; the API serves the built app from one origin',
]

const strong = 'font-semibold text-white'

// A principle with **keywords**: the parts between ** are shown bold, so the list can be skimmed.
function Emphasis({ text }: { text: string }) {
    const parts = text.split('**')
    return (
        <>
            {parts.map((part, i) =>
                i % 2 === 1 ? (
                    <strong key={i} className={strong}>
                        {part}
                    </strong>
                ) : (
                    part
                ),
            )}
        </>
    )
}

const methodColor = { GET: 'text-emerald-400', POST: 'text-amber-400', PUT: 'text-sky-400' }

export default function ProjectPage() {
    return (
        <div className="mx-auto flex max-w-[46.2rem] flex-col gap-10 py-6">
            <section className="rounded-lg border-l-4 border-blue-500 bg-gray-800 p-5">
                <h2 className="mb-3 text-2xl font-semibold">How this was built</h2>
                <div className="flex flex-col gap-3 text-gray-300">
                    <p>
                        I built this API <strong className={strong}>step by step</strong> to learn .NET, in practice and
                        in theory. An <strong className={strong}>AI assistant was my tutor</strong>: for each step it
                        explained one concept and gave me the code.{' '}
                        <strong className={strong}>I typed it in myself</strong>, ran it, checked it with tests, and
                        wrote down why each part is there, so{' '}
                        <strong className={strong}>I can explain all of it</strong>.
                    </p>
                    <p>
                        So it's <strong className={strong}>AI-guided, not AI-built</strong>. The first version, which AI
                        agents mostly wrote on their own, is kept in{' '}
                        <a href={`${REPO}/tree/main/practices`} className={TW.link}>
                            practices/
                        </a>{' '}
                        for comparison.
                    </p>
                </div>
            </section>

            <section>
                <h3 className="mb-3 text-xl font-semibold">The API</h3>
                <p className="text-gray-300">
                    An <strong className={strong}>ASP.NET Core API on .NET 10</strong> that imports the AS and ASA
                    companies in Horten and Tønsberg (about 7,000) and their roles from{' '}
                    <strong className={strong}>Brønnøysundregistrene</strong> into{' '}
                    <strong className={strong}>PostgreSQL</strong>. The import runs{' '}
                    <strong className={strong}>in the background behind a queue</strong>; the API serves search, company
                    pages and roles, protected by <strong className={strong}>JWT tokens</strong> with two permission
                    levels: reading, and starting imports.
                </p>
                <p className="mt-3">
                    <a href="/docs" className={TW.btn.primary + ' inline-block'}>
                        Open the API docs
                    </a>
                    <span className={`ml-3 text-sm ${TW.muted}`}>Read every endpoint and try it in the browser.</span>
                </p>
            </section>

            {/* Folded by default: <details> opens and closes by itself, no state needed. */}
            <details className="group">
                <summary className="cursor-pointer">
                    <h3 className="inline text-xl font-semibold">Endpoints</h3>
                    <span className={`ml-2 text-sm ${TW.muted}`}>
                        {endpoints.length}
                        <span className="group-open:hidden">, click to show</span>
                    </span>
                </summary>
                <ol className="mt-3 flex list-decimal flex-col gap-2 pl-6 marker:text-gray-500">
                    {endpoints.map((e) => (
                        <li key={e.method + e.path}>
                            <span className={`font-mono text-sm font-semibold ${methodColor[e.method]}`}>
                                {e.method}
                            </span>{' '}
                            <span className="font-mono text-sm text-gray-200">{e.path}</span>
                            <span className="block text-gray-400">
                                {e.what} <span className="text-gray-500">· {e.access}</span>
                            </span>
                        </li>
                    ))}
                </ol>
            </details>

            <section>
                <h3 className="mb-3 text-xl font-semibold">.NET principles used</h3>
                <ol className="flex list-decimal flex-col gap-1.5 pl-6 text-gray-300 marker:text-gray-500">
                    {principles.map((p) => (
                        <li key={p}>
                            <Emphasis text={p} />
                        </li>
                    ))}
                </ol>
            </section>

            <section>
                <h3 className="mb-3 text-xl font-semibold">Frontend principles used</h3>
                <ol className="flex list-decimal flex-col gap-1.5 pl-6 text-gray-300 marker:text-gray-500">
                    {frontendPrinciples.map((p) => (
                        <li key={p}>
                            <Emphasis text={p} />
                        </li>
                    ))}
                </ol>
                <p className={`mt-6 text-sm ${TW.muted}`}>
                    .NET 10 · ASP.NET Core · EF Core · PostgreSQL · xUnit · Testcontainers · React + TypeScript ·
                    Tailwind CSS · Docker · GitHub Actions ·{' '}
                    <a href={REPO} className={TW.link}>
                        Source on GitHub
                    </a>
                </p>
            </section>
        </div>
    )
}
