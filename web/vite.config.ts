import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
    plugins: [react(), tailwindcss()],
    server: {
        // In development the API runs on 5080; in production it serves this app itself (one origin).
        proxy: {
            '/api': 'http://localhost:5080',
            '/connect': 'http://localhost:5080',
            '/docs': 'http://localhost:5080',
            '/openapi': 'http://localhost:5080',
        },
    },
})
