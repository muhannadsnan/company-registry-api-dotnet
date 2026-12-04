import { useState, type SubmitEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { TW } from '../tw'

export default function HomePage() {
    const navigate = useNavigate()
    const [name, setName] = useState('')

    // The search itself lives on /companies; the home page only builds its URL.
    function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
        e.preventDefault()
        const trimmedName = name.trim()
        navigate(trimmedName ? `/companies?${new URLSearchParams({ name: trimmedName })}` : '/companies')
    }

    return (
        <div className="py-10 text-center">
            <h2 className="text-3xl font-semibold">Norwegian companies</h2>
            <p className="mx-auto mt-3 max-w-xl text-gray-400">
                Companies from Enhetsregisteret at Brønnøysundregistrene, imported into PostgreSQL by an ASP.NET Core
                API and searched here through its token-protected endpoints.
            </p>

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

            <p className="mt-4 text-sm">
                <Link to="/companies" className={TW.link}>
                    or browse all companies
                </Link>
            </p>
        </div>
    )
}
