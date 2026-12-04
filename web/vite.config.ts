import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
    plugins: [react(), tailwindcss()],
    server: {
        // In development the practice3 API runs on 5030; in production it serves this app itself (one origin).
        proxy: {
            '/api': 'http://localhost:5030',
            '/docs': 'http://localhost:5030',
            '/openapi': 'http://localhost:5030',
        },
    },
})
