import { queryOptions } from '@tanstack/react-query'
import type { MoviePage, Settings } from './types'

export async function get<T>(url: string, signal?: AbortSignal): Promise<T> {
  const response = await fetch(url, { signal })
  if (!response.ok) throw new Error(String(response.status))
  return response.json()
}

export const movies = (settings: Settings, page: string) => queryOptions<MoviePage, Error, MoviePage, readonly ['movies', Settings, string]>({
  queryKey: ['movies', settings, page] as const,
  placeholderData: (previous, query) => {
    const old = query?.queryKey[1]
    if (old?.locale === settings.locale && old.seed === settings.seed && query?.queryKey[2] === page)
      return previous
  },
  queryFn: ({ signal }) => get<MoviePage>(
    '/api/movies?' + new URLSearchParams({ ...settings, page }), signal),
})
