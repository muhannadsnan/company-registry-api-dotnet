import { Route, Routes } from 'react-router'
import Layout from './Layout'
import HomePage from './pages/HomePage'
import SearchPage from './pages/SearchPage'
import CompanyPage from './pages/CompanyPage'
import AboutPage from './pages/AboutPage'
import NotFoundPage from './pages/NotFoundPage'

export default function App() {
    return (
        <Routes>
            {/* A layout route: no path of its own; every page renders inside its <Outlet /> */}
            <Route element={<Layout />}>
                <Route path="/" element={<HomePage />} />
                <Route path="/companies" element={<SearchPage />} />
                <Route path="/companies/:orgnr" element={<CompanyPage />} />
                <Route path="/about" element={<AboutPage />} />
                <Route path="*" element={<NotFoundPage />} />
            </Route>
        </Routes>
    )
}
