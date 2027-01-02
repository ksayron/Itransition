import type { Movie } from './types'

export function posterUrl(movie: Movie, thumbnail = false) {
  const url = new URL(movie.posterUrl, location.origin)
  url.searchParams.set('v', '4')
  if (thumbnail) url.searchParams.set('thumbnail', 'true')
  return url.pathname + url.search
}

export function trailerUrl(movie: Movie) {
  return '/api/movies/' + encodeURIComponent(movie.id) + '/trailer?v=3'
}
