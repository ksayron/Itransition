import { createRoot } from 'react-dom/client'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { App } from './app/App'
import '@fontsource-variable/geist'
import './index.css'

const client = new QueryClient({
  defaultOptions: { queries: { retry: 1, retryDelay: 450, staleTime: Infinity, gcTime: 15000 } },
})

document.documentElement.classList.remove('dark')
createRoot(document.getElementById('root')!).render(<QueryClientProvider client={client}><App /></QueryClientProvider>)
