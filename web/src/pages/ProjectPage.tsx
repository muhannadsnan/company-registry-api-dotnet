import { TW } from '../tw'

const REPO = 'https://github.com/muhannadsnan/company-registry-api-dotnet'

const features = [
    'Imports the AS and ASA companies in Horten and Tønsberg (about 7,000) and their roles from Brønnøysundregistrene.',
    'The import runs in the background: the request answers at once, and a worker does the job.',
    'Importing twice changes nothing: new companies are added, changed ones updated, the rest left alone.',
    'Search companies by name, look one up by organisation number, and see who holds which role.',
    'Login with JWT tokens and two permission levels: reading, and starting imports.',
]

type Endpoint = { method: 'GET' | 'POST'; path: string; what: string; access: string }

const endpoints: Endpoint[] = [
    { method: 'POST', path: '/api/auth/login', what: 'Log in and get a token', access: 'Anyone' },
    { method: 'GET', path: '/api/companies?name=', what: 'Search companies, page by page', access: 'Reader' },
    { method: 'GET', path: '/api/companies/{orgnr}', what: 'One company', access: 'Anyone' },
    { method: 'GET', path: '/api/companies/{orgnr}/roles', what: 'Its board, CEO and other roles', access: 'Reader' },
    {
        method: 'GET',
        path: '/api/persons?name=',
        what: 'People and the companies they hold roles in',
        access: 'Reader',
    },
    {
        method: 'POST',
        path: '/api/imports',
        what: 'Start an import (202 at once, 409 if one is running)',
        access: 'Importer',
    },
    { method: 'GET', path: '/api/imports/{id}', what: 'How an import went', access: 'Importer' },
    { method: 'GET', path: '/health', what: 'Is the app up, and does the database answer?', access: 'Anyone' },
]

const concepts: { area: string; items: string }[] = [
    { area: 'API', items: 'Minimal APIs with route groups, typed results, validation, ProblemDetails errors' },
    { area: 'Structure', items: 'Dependency injection and lifetimes, configuration with the options pattern' },
    { area: 'Data', items: 'EF Core code-first, migrations, projections, a unique index and a check constraint' },
    { area: 'Background', items: 'A BackgroundService reading a queue: a Channel in memory, or RabbitMQ' },
    { area: 'Integration', items: 'A typed HttpClient with retries, for the Brønnøysund API' },
    { area: 'Security', items: 'JWT bearer tokens, policies per scope, secure by default, hashed passwords' },
    { area: 'Operations', items: 'Structured logs with a trace id per request, a global error handler, health checks' },
    { area: 'Testing', items: 'Integration tests on a real Postgres in Docker (Testcontainers), a fake Brreg' },
    { area: 'Delivery', items: 'Docker, GitHub Actions: tests on every push, then deploy' },
]

const methodColor = { GET: 'text-emerald-400', POST: 'text-amber-400' }

export default function ProjectPage() {
    return (
        <div className="mx-auto flex max-w-2xl flex-col gap-10 py-6">
            <section className="rounded-lg border-l-4 border-blue-500 bg-gray-800 p-5">
                <h2 className="mb-3 text-2xl font-semibold">How this was built</h2>
                <div className="flex flex-col gap-3 text-gray-300">
                    <p>
                        I built this API step by step to learn .NET, in practice and in theory. An AI assistant was my
                        tutor: for each step it explained one concept and gave me the code. I typed it in myself, ran
                        it, checked it with tests, and wrote down why each part is there, so I can explain all of it.
                    </p>
                    <p>
                        So it's AI-guided, not AI-built. The first version, which AI agents mostly wrote on their own,
                        is kept in{' '}
                        <a href={`${REPO}/tree/main/practices`} className={TW.link}>
                            practices/
                        </a>{' '}
                        for comparison.
                    </p>
                </div>
            </section>

            <section>
                <h3 className="mb-3 text-xl font-semibold">What it does</h3>
                <ul className="flex list-disc flex-col gap-2 pl-5 text-gray-300 marker:text-gray-500">
                    {features.map((f) => (
                        <li key={f}>{f}</li>
                    ))}
                </ul>
            </section>

            <section>
                <h3 className="mb-1 text-xl font-semibold">Endpoints</h3>
                <p className={`mb-3 text-sm ${TW.muted}`}>
                    Try them on the{' '}
                    <a href="/docs" className={TW.link}>
                        API docs page
                    </a>
                    . This site logs in as a read-only demo reader.
                </p>
                <div className="overflow-x-auto rounded-lg border border-gray-800">
                    <table className="w-full text-left text-sm">
                        <tbody className="divide-y divide-gray-800">
                            {endpoints.map((e) => (
                                <tr key={e.method + e.path} className="bg-gray-900">
                                    <td className={`py-2 pr-2 pl-3 font-mono font-semibold ${methodColor[e.method]}`}>
                                        {e.method}
                                    </td>
                                    <td className="py-2 pr-3">
                                        <div className="font-mono text-gray-200">{e.path}</div>
                                        <div className={TW.muted}>{e.what}</div>
                                    </td>
                                    <td className="py-2 pr-3 text-right whitespace-nowrap text-gray-400">{e.access}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            </section>

            <section>
                <h3 className="mb-3 text-xl font-semibold">.NET concepts in it</h3>
                <dl className="grid grid-cols-1 gap-x-4 gap-y-3 sm:grid-cols-[7rem_1fr]">
                    {concepts.map((c) => (
                        <div key={c.area} className="contents">
                            <dt className="font-semibold text-gray-200">{c.area}</dt>
                            <dd className="mb-2 text-gray-300 sm:mb-0">{c.items}</dd>
                        </div>
                    ))}
                </dl>
                <p className={`mt-5 text-sm ${TW.muted}`}>
                    .NET 10 · ASP.NET Core · EF Core · PostgreSQL · xUnit · Testcontainers · React + TypeScript · Docker
                    · GitHub Actions ·{' '}
                    <a href={REPO} className={TW.link}>
                        Source on GitHub
                    </a>
                </p>
            </section>
        </div>
    )
}
