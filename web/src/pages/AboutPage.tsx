import { TW } from '../tw'

export default function AboutPage() {
    return (
        <div className="mx-auto max-w-2xl py-6">
            <h2 className="mb-4 text-2xl font-semibold">About</h2>
            <div className="flex flex-col gap-4 text-gray-300">
                <p>
                    A small full-stack demo over Norwegian company data. An ASP.NET Core Web API imports companies from
                    Enhetsregisteret (Brønnøysundregistrene) into PostgreSQL in a background job, and serves them
                    through a search API protected by scoped bearer tokens. This React app sits on top.
                </p>
                <p>
                    <span className="font-semibold text-gray-200">How this page gets its data:</span> it asks{' '}
                    <code className="rounded bg-gray-800 px-1 font-mono text-sm">/connect/token</code> for a short-lived
                    token as a read-only demo client (scope{' '}
                    <code className="rounded bg-gray-800 px-1 font-mono text-sm">companies.read</code>), and sends it
                    with every request. That client stands in for Maskinporten. A real frontend would log its users in
                    instead of holding a client secret.
                </p>
                <p className={TW.muted}>
                    .NET 10 · ASP.NET Core · Entity Framework Core · PostgreSQL · xUnit · Testcontainers · React +
                    TypeScript (Vite, Tailwind CSS) · Docker · GitHub Actions
                </p>
                <p>
                    <a href="/docs" className={TW.link}>
                        API docs
                    </a>{' '}
                    ·{' '}
                    <a href="https://github.com/muhannadsnan/company-registry-api-dotnet" className={TW.link}>
                        Source on GitHub
                    </a>
                </p>
            </div>
        </div>
    )
}
