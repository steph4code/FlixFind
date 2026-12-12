import { defineConfig } from '@hey-api/openapi-ts'

// Run with the API up: `pnpm generate:api`. Set OPENAPI_URL to read from a different address.
export default defineConfig({
  input: process.env.OPENAPI_URL ?? 'http://localhost:5080/openapi/v1.json',
  output: 'src/lib/api/generated',
  plugins: [
    {
      name: '@hey-api/client-fetch',
      // Don't bake the spec's server address into generated code; the base URL is set at runtime.
      baseUrl: false,
      // Base URL and other runtime settings live in src/lib/api/client.ts. Path is from this folder.
      runtimeConfigPath: './src/lib/api/client',
    },
    '@tanstack/react-query',
  ],
})
