import { ApiError, type Address } from './api'

export function errorMessage(e: unknown, orgnr: string): string {
    if (!(e instanceof ApiError)) return 'Could not reach the server'
    if (e.status === 400) return `"${orgnr}" is not a valid organisation number`
    if (e.status === 404) return `No company with orgnr ${orgnr}`
    return `Loading failed (${e.status})`
}

// "Storgata 1, 3110 Tønsberg": the parts that exist, in order.
export function formatAddress(a: Address): string {
    const place = [a.postalCode, a.postalPlace].filter(Boolean).join(' ')
    return [a.street, place].filter(Boolean).join(', ') || '–'
}
