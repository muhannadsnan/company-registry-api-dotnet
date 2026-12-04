// The C# records, as the JSON arrives (camelCase).
export type Address = {
    street: string | null
    postalCode: string | null
    postalPlace: string | null
    municipalityNumber: string | null
    municipality: string | null
}

export type Company = {
    organisationNumber: string
    name: string
    organisationFormCode: string
    address: Address
    registrationDate: string | null
    lastChangedAt: string | null
}

// What the practice3 API sends. It has no address and no change date, so toCompany fills those with null
// and the pages show "–". The new frontend will use this shape directly.
type CompanyDto = {
    orgnr: string
    name: string
    orgForm: string
    registrationDate: string | null
}

function toCompany(c: CompanyDto): Company {
    return {
        organisationNumber: c.orgnr,
        name: c.name,
        organisationFormCode: c.orgForm,
        address: { street: null, postalCode: null, postalPlace: null, municipalityNumber: null, municipality: null },
        registrationDate: c.registrationDate,
        lastChangedAt: null,
    }
}

export type PagedResult<T> = {
    items: T[]
    page: number
    pageSize: number
    totalCount: number
}

// fetch doesn't throw on 4xx/5xx; this does, and carries the status.
export class ApiError extends Error {
    status: number
    constructor(status: number, message: string) {
        super(message)
        this.status = status
    }
}

let token: string | null = null

// The public, read-only demo account (scope companies.read). Its password is public on purpose: the account
// can only read. A real frontend would show a login form and use each user's own token.
async function getToken(): Promise<string> {
    if (token) return token

    const response = await fetch('/api/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ username: 'demo-reader', password: 'read-only-demo' }),
    })
    if (!response.ok) throw new ApiError(response.status, `Login failed (${response.status})`)

    const data: { token: string } = await response.json()
    token = data.token
    return token
}

// Every API call goes through here: the one place that knows about the token.
async function apiFetch<T>(url: string, retry = true): Promise<T> {
    const response = await fetch(url, { headers: { Authorization: `Bearer ${await getToken()}` } })
    if (response.status === 401 && retry) {
        token = null // the token lives an hour; a page left open gets a new one, once
        return apiFetch<T>(url, false)
    }
    if (!response.ok) throw new ApiError(response.status, `${response.status} ${response.statusText}`)
    return response.json()
}

export async function searchCompanies(name: string, page = 1, pageSize = 20): Promise<PagedResult<Company>> {
    const params = new URLSearchParams({ name, page: String(page), pageSize: String(pageSize) })
    const result = await apiFetch<PagedResult<CompanyDto>>(`/api/companies?${params}`)
    return { ...result, items: result.items.map(toCompany) }
}

export async function getCompany(orgnr: string): Promise<Company> {
    return toCompany(await apiFetch<CompanyDto>(`/api/companies/${encodeURIComponent(orgnr)}`))
}
