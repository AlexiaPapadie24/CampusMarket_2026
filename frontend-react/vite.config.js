import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// The dev server runs on http://localhost:5173, one of the origins allowed by the API (Cors:AllowedOrigins).
export default defineConfig({
    plugins: [react()],
    server: { port: 5173, strictPort: true }
});
