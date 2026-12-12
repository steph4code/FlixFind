import { QueryClient } from '@tanstack/react-query'

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // One retry smooths over a blip; more just delays the error state.
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
})
