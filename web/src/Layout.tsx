import { NavLink, Outlet } from 'react-router'
import { TW } from './tw'

export default function Layout() {
    function navClass({ isActive }: { isActive: boolean }) {
        return isActive ? 'font-semibold text-white' : 'text-gray-400 hover:text-white'
    }

    return (
        <div className="flex min-h-screen flex-col bg-gray-900 text-gray-200">
            <header className="border-b border-gray-700 bg-gray-800">
                <div className="mx-auto flex max-w-4xl flex-wrap items-center gap-x-6 gap-y-2 px-4 py-3">
                    <h1 className="text-xl font-semibold">
                        <NavLink to="/">Company Registry</NavLink>
                    </h1>
                    <nav className="flex flex-1 items-center justify-between gap-4 text-sm">
                        <div className="flex gap-4">
                            <NavLink to="/" className={navClass}>
                                Home
                            </NavLink>
                            <NavLink to="/companies" className={navClass}>
                                Search
                            </NavLink>
                            <NavLink to="/about" className={navClass}>
                                About
                            </NavLink>
                        </div>
                        <span className="rounded border border-gray-700 px-2 py-0.5 text-xs text-gray-400">
                            Read-only demo
                        </span>
                    </nav>
                </div>
            </header>

            <main className="mx-auto w-full max-w-4xl flex-1 px-4 py-6">
                <Outlet /> {/* the matching child route renders here */}
            </main>

            <footer className="border-t border-gray-700 bg-gray-800 py-4 text-center text-sm text-gray-500">
                <p>
                    Public data from Brønnøysundregistrene ·{' '}
                    <a href="/docs" className={TW.link}>
                        API docs
                    </a>{' '}
                    ·{' '}
                    <a href="https://github.com/muhannadsnan/company-registry-api-dotnet" className={TW.link}>
                        Source on GitHub
                    </a>
                </p>
            </footer>
        </div>
    )
}
