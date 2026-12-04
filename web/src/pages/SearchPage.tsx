import { useEffect, useState, type SubmitEvent } from 'react'
import { Link, useSearchParams } from 'react-router'
import { ApiError, searchCompanies, type Company, type PagedResult } from '../api'
import Paginator from '../components/Paginator'
import { TW } from '../tw'

export default function SearchPage() {
    // The search lives in the URL (?name=bil&page=2): a link or a refresh shows the same results.
    const [searchParams, setSearchParams] = useSearchParams()
    const query = searchParams.get('name') ?? ''
    const page = Number(searchParams.get('page')) || 1 // missing, "abc" or 0 → 1

    const [name, setName] = useState(query) // what's in the input
    const [result, setResult] = useState<PagedResult<Company> | null>(null)
    const [error, setError] = useState<string | null>(null)
    const [loading, setLoading] = useState(true) // true: the first search starts right away

    useEffect(() => {
        let ignore = false // set when this search is outdated
        searchCompanies(query, page)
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
            ignore = true // cleanup: runs before the next search, or when the page goes away
        }
    }, [query, page])

    function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
        e.preventDefault()
        const trimmedName = name.trim()
        if (trimmedName === query && page === 1) return // same query: the effect won't rerun, so loading would never end
        setLoading(true)
        setSearchParams(trimmedName ? { name: trimmedName } : {}) // no page param = page 1
    }

    function handlePageChange(newPage: number) {
        setLoading(true)
        const params = new URLSearchParams(searchParams) // a copy, so the name stays
        params.set('page', String(newPage))
        setSearchParams(params)
    }

    // Narrow screens show orgnr and name; from "sm" up, the form and the place too.
    const row = 'grid grid-cols-[7rem_1fr] items-baseline gap-4 px-4 py-2 sm:grid-cols-[8rem_1fr_4rem_9rem]'

    return (
        <>
            <form onSubmit={handleSubmit} className="mb-4 flex gap-2">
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

            {loading && <p className={TW.muted}>Loading...</p>}
            {!loading && error && (
                <p role="alert" className={TW.error}>
                    {error}
                </p>
            )}
            {!loading && result && (
                <>
                    <p className="mb-2 text-sm text-gray-400">{result.totalCount} companies</p>
                    <div className="overflow-hidden rounded-lg border border-gray-800">
                        <div className={`${row} bg-gray-700 font-semibold text-gray-400`}>
                            <span>Orgnr</span>
                            <span>Name</span>
                            <span className="hidden sm:block">Form</span>
                            <span className="hidden sm:block">Place</span>
                        </div>
                        {result.items.map((c) => (
                            <Link
                                to={`/companies/${c.organisationNumber}`}
                                state={{ backUrl: `/companies?${searchParams}` }}
                                key={c.organisationNumber}
                                className={`${row} border-t border-gray-800 text-gray-400 hover:bg-gray-800`}
                            >
                                <span className="font-mono text-sm">{c.organisationNumber}</span>
                                <span className="text-gray-200">{c.name}</span>
                                <span className="hidden sm:block">{c.organisationFormCode}</span>
                                <span className="hidden sm:block">{c.address.postalPlace ?? '–'}</span>
                            </Link>
                        ))}
                    </div>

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
