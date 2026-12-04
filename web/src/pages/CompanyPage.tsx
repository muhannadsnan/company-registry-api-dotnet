import { useEffect, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { getCompany, type Company } from '../api'
import { errorMessage, formatAddress } from '../helpers'
import { TW } from '../tw'

export default function CompanyPage() {
    const { orgnr = '' } = useParams() // from the URL /companies/:orgnr
    const [company, setCompany] = useState<Company | null>(null)
    const [error, setError] = useState<string | null>(null)
    const [loading, setLoading] = useState(true)

    // Back to the exact search (name and page) we came from; a direct link goes to the plain search.
    const backUrl = useLocation().state?.backUrl ?? '/companies'

    useEffect(() => {
        let ignore = false
        getCompany(orgnr)
            .then((data) => {
                if (!ignore) setCompany(data)
            })
            .catch((e) => {
                if (!ignore) setError(errorMessage(e, orgnr))
            })
            .finally(() => {
                if (!ignore) setLoading(false)
            })
        return () => {
            ignore = true
        }
    }, [orgnr])

    const municipality = company?.address.municipality
    const municipalityNumber = company?.address.municipalityNumber

    return (
        <>
            <Link
                to={backUrl}
                className="inline-block rounded bg-gray-800 px-4 py-2 text-sm text-blue-400 hover:bg-gray-700"
            >
                ← Back to search
            </Link>

            {loading && <p className={`mt-6 ${TW.muted}`}>Loading...</p>}
            {!loading && error && (
                <p role="alert" className={`mt-6 ${TW.error}`}>
                    {error}
                </p>
            )}
            {!loading && company && (
                <>
                    <h2 className="mt-6 mb-4 text-center text-2xl font-semibold">{company.name}</h2>
                    <dl className="mx-auto grid max-w-lg grid-cols-[10rem_1fr] items-baseline gap-x-4 gap-y-2 rounded-lg border border-gray-800 bg-gray-900 p-4">
                        <dt className="text-gray-400">Orgnr</dt>
                        <dd className="font-mono">{company.organisationNumber}</dd>
                        <dt className="text-gray-400">Form</dt>
                        <dd>{company.organisationFormCode}</dd>
                        <dt className="text-gray-400">Address</dt>
                        <dd>{formatAddress(company.address)}</dd>
                        <dt className="text-gray-400">Municipality</dt>
                        <dd>
                            {municipality ?? '–'}
                            {municipalityNumber && <span className="text-gray-500"> ({municipalityNumber})</span>}
                        </dd>
                        <dt className="text-gray-400">Registered</dt>
                        <dd>{company.registrationDate ?? '–'}</dd>
                        <dt className="text-gray-400">Changed by import</dt>
                        <dd>{company.lastChangedAt?.slice(0, 10) ?? '–'}</dd>
                    </dl>
                </>
            )}
        </>
    )
}
