import { useEffect, useState } from 'react'
import { ApiError, getNote, saveNote, type CompanyNoteDto } from '../api'
import { TW } from '../tw'

// The admin's note on a company. Everyone logged in reads it; only an admin (import scope) can edit it.
export default function CompanyNote({ orgnr, canEdit }: { orgnr: string; canEdit: boolean }) {
    const [current, setCurrent] = useState<CompanyNoteDto | null>(null) // the note and its version, as last read or saved
    const [text, setText] = useState('') // what's in the text box
    const [theirs, setTheirs] = useState<string | null>(null) // after a 409: the note someone else saved
    const [message, setMessage] = useState<string | null>(null)
    const [saving, setSaving] = useState(false)

    useEffect(() => {
        getNote(orgnr)
            .then((data) => {
                setCurrent(data)
                setText(data.note ?? '')
            })
            .catch(() => setMessage('Could not load the note'))
    }, [orgnr])

    async function handleSave() {
        if (!current) return
        setSaving(true)
        setMessage(null)
        try {
            // The version we read goes back with the save. If someone saved since, the API answers 409.
            const saved = await saveNote(orgnr, text, current.version)
            setCurrent(saved)
            setText(saved.note ?? '')
            setTheirs(null)
            setMessage('Saved')
        } catch (e) {
            if (e instanceof ApiError && e.status === 409) {
                // Read again: their note and its new version. The text box keeps what you typed,
                // so saving again replaces their note on purpose, with it in view.
                const latest = await getNote(orgnr).catch(() => null)
                if (latest) {
                    setCurrent(latest)
                    setTheirs(latest.note ?? '')
                } else {
                    setMessage('Someone else saved first. Reload the page to see their note.')
                }
            } else {
                setMessage('Saving failed')
            }
        } finally {
            setSaving(false)
        }
    }

    if (!canEdit) {
        if (!current?.note) return null // readers see a note only when there is one
        return (
            <section className="mt-6">
                <h3 className="mb-2 text-lg font-semibold">Note</h3>
                <p className="whitespace-pre-wrap rounded-lg border border-gray-800 bg-gray-900 p-4">{current.note}</p>
            </section>
        )
    }

    return (
        <section className="mt-6">
            <h3 className="mb-2 text-lg font-semibold">Note</h3>
            <textarea
                value={text}
                onChange={(e) => setText(e.target.value)}
                maxLength={2000}
                rows={3}
                placeholder="A note for everyone who logs in. Only admins can change it."
                className={`w-full ${TW.input}`}
            />
            {theirs !== null && (
                <p role="alert" className="mt-2 rounded border border-amber-700 bg-amber-950 p-3 text-amber-200">
                    Someone else saved first. Their note: “{theirs || '(empty)'}”. Save again to replace it with yours.
                </p>
            )}
            <div className="mt-2 flex items-center gap-3">
                <button
                    onClick={handleSave}
                    disabled={saving || !current || text === (current.note ?? '')}
                    className={TW.btn.primary}
                >
                    {saving ? 'Saving...' : 'Save note'}
                </button>
                {message && <span className={TW.muted}>{message}</span>}
            </div>
        </section>
    )
}
