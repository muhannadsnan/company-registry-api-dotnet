import { clearSession, loadSession } from './auth/session'

// The C# records, as the JSON arrives (camelCase).
export type CompanyDto = {
    orgnr: string
    name: string
    orgForm: string
    registrationDate: string | null
}

export type PageResult<T> = {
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

// A role holder is a person or a unit (another company); the other fields are null.
export type CompanyRoleDto = {
    roleType: string // Brreg's code, e.g. DAGL; roleName() in helpers.ts gives the words
    resigned: boolean
    personId: number | null
    personName: string | null
    birthYear: number | null // the year only: the site is public
    unitOrgnr: string | null
    unitName: string | null
}

//====================================================

// Every API call goes through here: the one place that knows about the token.
async function apiFetch<T>(url: string, init?: RequestInit): Promise<T> {
    const session = loadSession()
    const headers = new Headers(init?.headers)
    if (session) headers.set('Authorization', `Bearer ${session.token}`)
    const response = await fetch(url, { ...init, headers })
    // Session expired or invalidated, not wrong username/password..
    // Therefore we don't use apiFetch in LoginPage
    if (response.status === 401 && session) {
        clearSession()
        window.dispatchEvent(new Event('auth:expired')) // which AuthProvider listens to
    }
    if (!response.ok) throw new ApiError(response.status, `${response.status} ${response.statusText}`)
    return response.json()
}

export function searchCompanies(name: string, page = 1, pageSize = 20) {
    const params = new URLSearchParams({ name, page: String(page), pageSize: String(pageSize) })
    return apiFetch<PageResult<CompanyDto>>(`/api/companies?${params}`)
}

export function getCompany(orgnr: string) {
    return apiFetch<CompanyDto>(`/api/companies/${encodeURIComponent(orgnr)}`)
}

export function getRoles(orgnr: string) {
    return apiFetch<CompanyRoleDto[]>(`/api/companies/${encodeURIComponent(orgnr)}/roles`)
}

//=========================== PERSONS

// A person with the companies they hold roles in. The birth year only: the site is public.
export type PersonDto = {
    id: number
    name: string
    birthYear: number
    roles: PersonRoleDto[]
}

export type PersonRoleDto = {
    orgnr: string
    companyName: string
    roleType: string // Brreg's code, e.g. DAGL; roleName() in helpers.ts gives the words
    resigned: boolean
}

// The API needs at least 2 letters, so a search can't list every person.
export function searchPersons(name: string, page = 1, pageSize = 20) {
    const params = new URLSearchParams({ name, page: String(page), pageSize: String(pageSize) })
    return apiFetch<PageResult<PersonDto>>(`/api/persons?${params}`)
}

//=========================== NOTE

export type CompanyNoteDto = {
    note: string | null
    version: number // the row's version: it goes back with the save, so a save based on an old read gets 409
}

export function getNote(orgnr: string) {
    return apiFetch<CompanyNoteDto>(`/api/companies/${encodeURIComponent(orgnr)}/note`)
}

export function saveNote(orgnr: string, note: string, version: number) {
    return apiFetch<CompanyNoteDto>(`/api/companies/${encodeURIComponent(orgnr)}/note`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ note, version }),
    })
}

//=========================== IMPORT

export type ImportStatus = 'Queued' | 'Running' | 'Succeeded' | 'Failed' | 'Abandoned'

export type ImportRunDto = {
    id: number
    status: ImportStatus
    queuedAt: string
    startedAt: string | null
    finishedAt: string | null
    read: number
    inserted: number
    updated: number
    unchanged: number
    rejected: number
    rolesSaved: number
    error: string | null
    traceId: string | null // the trace id of the request that started it, the same in every log line
}

export function listImports() {
    return apiFetch<ImportRunDto[]>('/api/imports')
}

export function startImport() {
    return apiFetch<ImportRunDto>('/api/imports', { method: 'POST' })
}
