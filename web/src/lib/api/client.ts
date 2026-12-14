import { getAccessToken } from '../auth/token'
import type { CreateClientConfig } from './generated/client.gen'

// Endpoints already include the "/api" prefix, so same-origin requests work as is.
// In dev, Vite proxies "/api" to the API (see vite.config.ts). Set VITE_API_URL to point elsewhere.
// `auth` supplies the Cognito access token. The generated client only sends it for
// operations whose OpenAPI document declares a bearer security scheme.
export const createClientConfig: CreateClientConfig = (config) => ({
  ...config,
  baseUrl: import.meta.env.VITE_API_URL ?? '',
  auth: () => getAccessToken(),
})
