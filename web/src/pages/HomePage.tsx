import { useState, type SubmitEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { TW } from '../tw'

export default function HomePage() {
    const { session } = useAuth()
    const navigate = useNavigate()
    const [name, setName] = useState('')

    // The search itself lives on /search (behind the login); the home page only builds its URL.
    function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
        e.preventDefault()
        const trimmedName = name.trim()
        navigate(trimmedName ? `/search?${new URLSearchParams({ name: trimmedName })}` : '/search')
    }

    return (
        <div className="py-10 text-center">
            <h2 className="text-3xl font-semibold">Norwegian companies</h2>
            <p className="mx-auto mt-3 max-w-xl text-gray-400">
                Companies and their roles from Brønnøysundregistrene, imported into PostgreSQL by an ASP.NET Core API
                and searched here through its token-protected endpoints.
            </p>
            {session && <p className="mt-2 text-gray-500">Logged in as {session.username}</p>}

            <form onSubmit={handleSubmit} className="mx-auto mt-8 flex max-w-lg gap-2">
                <input
                    type="text"
                    value={name}
                    onChange={(e) => setName(e.target.value)}
                    placeholder="Company name, e.g. bil"
                    className={`flex-1 ${TW.input}`}
                />
                <button type="submit" className={TW.btn.primary}>
                    Search
                </button>
            </form>
            {!session && (
                <p className={`mt-3 text-sm ${TW.muted}`}>Search needs a login; the demo account is one click.</p>
            )}

            <p className="mt-8 text-sm">
                <Link to="/project" className={TW.link}>
                    How it was built, the endpoints and the .NET concepts →
                </Link>
            </p>
        </div>
    )
}
