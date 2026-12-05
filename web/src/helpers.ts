import { ApiError } from './api'

export function errorMessage(e: unknown, orgnr: string): string {
    if (!(e instanceof ApiError)) return 'Could not reach the server'
    if (e.status === 400) return `"${orgnr}" is not a valid organisation number`
    if (e.status === 404) return `No company with orgnr ${orgnr}`
    return `Loading failed (${e.status})`
}

// Brreg's role codes in words. An unknown code is shown as it is.
const roleNames: Record<string, string> = {
    DAGL: 'CEO',
    LEDE: 'Chair of the board',
    NEST: 'Deputy chair',
    MEDL: 'Board member',
    VARA: 'Deputy board member',
    REVI: 'Auditor',
    REGN: 'Accountant',
    KONT: 'Contact person',
    DTPR: 'Partner',
    DTSO: 'Partner',
    INNH: 'Owner',
    FFØR: 'Business manager',
}

export function roleName(code: string): string {
    return roleNames[code] ?? code
}
