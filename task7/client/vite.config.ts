import { defineConfig } from "vite"
import { cpSync } from "node:fs"
import react from "@vitejs/plugin-react"
import tailwind from "@tailwindcss/vite"
import { fileURLToPath, URL } from "node:url"

export default defineConfig({
  plugins: [
    react(),
    tailwind(),
    {
      name: "editor-fonts",
      apply: "build",
      writeBundle() {
        cpSync("node_modules/@excalidraw/excalidraw/dist/prod/fonts", "../api/wwwroot/fonts", {
          recursive: true,
        })
      },
    },
  ],
  resolve: { alias: { "@": fileURLToPath(new URL("./src", import.meta.url)) } },
  build: { outDir: "../api/wwwroot", emptyOutDir: true },
  server: {
    proxy: { "/api": "http://127.0.0.1:5077", "/sync": { target: "ws://127.0.0.1:5077", ws: true } },
  },
})
