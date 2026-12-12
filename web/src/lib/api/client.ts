import type { CreateClientConfig } from './generated/client.gen'

// Endpoints already include the "/api" prefix, so same-origin requests work as is.
// In dev, Vite proxies "/api" to the API (see vite.config.ts). Set VITE_API_URL to point elsewhere.
export const createClientConfig: CreateClientConfig = (config) => ({
  ...config,
  baseUrl: import.meta.env.VITE_API_URL ?? '',
})
