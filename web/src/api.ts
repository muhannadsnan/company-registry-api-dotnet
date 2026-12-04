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
    lastChangedAt: string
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

// A public, read-only demo client (scope companies.read), standing in for Maskinporten. Fine for a demo;
// a real frontend never holds a client secret: it would log the user in and get a token for that user.
async function getToken(): Promise<string> {
    if (token) return token

    const response = await fetch('/connect/token', {
        method: 'POST',
        body: new URLSearchParams({
            grant_type: 'client_credentials',
            client_id: 'demo-reader',
            client_secret: 'reader-secret',
        }),
    })
    if (!response.ok) throw new ApiError(response.status, `Token request failed (${response.status})`)

    const data: { access_token: string } = await response.json()
    token = data.access_token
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

export function searchCompanies(name: string, page = 1, pageSize = 20) {
    const params = new URLSearchParams({ name, page: String(page), pageSize: String(pageSize) })
    return apiFetch<PagedResult<Company>>(`/api/companies?${params}`)
}

export function getCompany(orgnr: string) {
    return apiFetch<Company>(`/api/companies/${encodeURIComponent(orgnr)}`)
}
