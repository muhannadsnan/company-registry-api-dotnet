import { Link } from 'react-router'
import { TW } from '../tw'

export default function NotFoundPage() {
    return (
        <div className="py-10 text-center">
            <p className="text-gray-400">Page not found.</p>
            <Link to="/" className={`mt-4 inline-block ${TW.link}`}>
                Go to the home page
            </Link>
        </div>
    )
}
