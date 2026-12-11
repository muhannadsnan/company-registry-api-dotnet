import { NavLink, Outlet } from 'react-router'
import { useAuth } from './auth/AuthContext'
import { TW } from './tw'

export default function Layout() {
    const { session, logout } = useAuth()
    const canImport = session?.scopes.includes('companies.import') ?? false

    function navClass({ isActive }: { isActive: boolean }) {
        return isActive ? 'font-semibold text-white' : 'text-gray-400 hover:text-white'
    }
    return (
        <>
            <div className="flex min-h-screen flex-col bg-gray-900 text-gray-200">
                <header className="border-b border-gray-700 bg-gray-800">
                    <div className="mx-auto flex max-w-4xl flex-wrap items-center justify-between gap-x-6 gap-y-2 px-4 py-3">
                        <h1 className="text-xl font-semibold">
                            <NavLink to="/">Company Registry</NavLink>
                        </h1>
                        {session ? (
                            <nav className="flex flex-1 flex-wrap items-center justify-between gap-x-4 gap-y-2 text-sm">
                                <div className="flex gap-4">
                                    <NavLink to="/" className={navClass}>
                                        Home
                                    </NavLink>
                                    <NavLink to="/search" className={navClass}>
                                        Companies
                                    </NavLink>
                                    <NavLink to="/people" className={navClass}>
                                        People
                                    </NavLink>
                                    {canImport && (
                                        <NavLink to="/imports" className={navClass}>
                                            Imports
                                        </NavLink>
                                    )}
                                    <NavLink to="/project" className={navClass}>
                                        Docs
                                    </NavLink>
                                </div>
                                <div className="flex flex-wrap items-center gap-x-4 gap-y-1">
                                    <span className="text-gray-500"> Welcome, {session.username}</span>
                                    <span>({session.scopes.join(', ')})</span>
                                    <button onClick={logout} className={TW.btn.secondary}>
                                        Log out
                                    </button>
                                </div>
                            </nav>
                        ) : (
                            <nav className="flex flex-1 items-center justify-between gap-4 text-sm">
                                <div className="flex gap-4">
                                    <NavLink to="/" className={navClass}>
                                        Home
                                    </NavLink>
                                    <NavLink to="/project" className={navClass}>
                                        Docs
                                    </NavLink>
                                </div>
                                <NavLink to="/login" className={TW.btn.secondary}>
                                    Log in
                                </NavLink>
                            </nav>
                        )}
                    </div>
                </header>

                <main className="mx-auto w-full max-w-4xl flex-1 px-4 py-6">
                    <Outlet /> {/* the matching child route renders here */}
                </main>

                <footer className="border-t border-gray-700 py-4 text-center text-sm text-gray-500 bg-gray-800">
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
        </>
    )
}
