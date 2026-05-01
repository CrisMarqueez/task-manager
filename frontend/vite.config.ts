import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Vite executa este arquivo no Node. Em alguns ambientes (ex.: Node 16),
// `globalThis.crypto.getRandomValues` pode não existir, mas o Vite usa isso
// durante o resolveConfig. Garantimos um fallback via `node:crypto`.
import { webcrypto } from 'node:crypto'

if (!globalThis.crypto) {
  // @ts-ignore - polyfill para ambiente Node
  globalThis.crypto = webcrypto
} else if (!('getRandomValues' in globalThis.crypto)) {
  // @ts-ignore - polyfill para ambiente Node
  globalThis.crypto.getRandomValues = webcrypto.getRandomValues.bind(webcrypto)
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
})
