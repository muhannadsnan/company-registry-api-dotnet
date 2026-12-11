import { useEffect, useState, type SubmitEvent } from 'react'
import { Link, useSearchParams } from 'react-router'
import { ApiError, searchPersons, type PageResult, type PersonDto } from '../api'
import Paginator from '../components/Paginator'
import { roleName } from '../helpers'
import { TW } from '../tw'

// The same shape as SearchPage: the search lives in the URL (?name=&page=), an effect runs it.
export default function PersonSearchPage() {
    const [searchParams, setSearchParams] = useSearchParams()
    const query = searchParams.get('name') ?? ''
    const page = Number(searchParams.get('page')) || 1

    const [name, setName] = useState(query) // what's in the input
    const [result, setResult] = useState<PageResult<PersonDto> | null>(null)
    const [error, setError] = useState<string | null>(null)
    const [loading, setLoading] = useState(query.length >= 2) // no search until there are 2 letters

    useEffect(() => {
        if (query.length < 2) return // the API needs at least 2 letters
        let ignore = false
        searchPersons(query, page)
            .then((data) => {
                if (!ignore) {
                    setResult(data)
                    setError(null)
                }
            })
            .catch((e) => {
                if (!ignore) {
                    setResult(null)
                    setError(e instanceof ApiError ? `Search failed (${e.status})` : 'Could not reach the server')
                }
            })
            .finally(() => {
                if (!ignore) setLoading(false)
            })
        return () => {
            ignore = true
        }
    }, [query, page])

    function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
        e.preventDefault()
        const trimmedName = name.trim()
        if (trimmedName.length < 2) {
            setResult(null)
            setError('Type at least 2 letters of a name')
            return
        }
        if (trimmedName === query && page === 1) return // same search: the effect won't rerun
        setLoading(true)
        setSearchParams({ name: trimmedName })
    }

    function handlePageChange(newPage: number) {
        setLoading(true)
        const params = new URLSearchParams(searchParams)
        params.set('page', String(newPage))
        setSearchParams(params)
    }

    return (
        <>
            <form onSubmit={handleSubmit} className="mb-4 flex gap-2">
                <input
                    type="text"
                    value={name}
                    onChange={(e) => setName(e.target.value)}
                    placeholder="Person name, at least 2 letters"
                    className={`flex-1 ${TW.input}`}
                />
                <button type="submit" className={TW.btn.primary}>
                    Search
                </button>
            </form>

            {loading && <p className={TW.muted}>Loading...</p>}
            {!loading && error && (
                <p role="alert" className={TW.error}>
                    {error}
                </p>
            )}
            {!loading && result && (
                <>
                    <p className="mb-2 text-sm text-gray-400">{result.totalCount} people</p>
                    <ul className="flex flex-col gap-3">
                        {result.items.map((p) => (
                            <li key={p.id} className="rounded-lg border border-gray-800 bg-gray-900 p-4">
                                <div className="flex justify-between">
                                    <span className="font-semibold">{p.name}</span>
                                    <span className="text-sm text-gray-500">{p.birthYear}</span>
                                </div>
                                <ul className="mt-2 flex flex-col gap-1 text-sm">
                                    {p.roles.map((r, i) => (
                                        <li
                                            key={`${i}-${r.orgnr}-${r.roleType}`}
                                            className={r.resigned ? 'text-gray-500 line-through' : ''}
                                        >
                                            <span className="text-gray-400">{roleName(r.roleType)}:</span>{' '}
                                            <Link
                                                to={`/companies/${r.orgnr}`}
                                                state={{ backUrl: `/people?${searchParams}` }}
                                                className={TW.link}
                                            >
                                                {r.companyName}
                                            </Link>
                                        </li>
                                    ))}
                                </ul>
                            </li>
                        ))}
                    </ul>

                    <Paginator
                        page={result.page}
                        pageSize={result.pageSize}
                        totalCount={result.totalCount}
                        onPageChange={handlePageChange}
                    />
                </>
            )}
        </>
    )
}
