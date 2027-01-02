export type Settings = {
  locale: string
  seed: string
  likes: string
  reviews: string
}

export type Catalogue = {
  defaults: Omit<Settings, 'likes' | 'reviews'> & { likes: number; reviews: number }
  locales: { locale: string; label: string }[]
  pageSize: number
}

export type Movie = {
  id: string
  index: string
  title: string
  cast: string[]
  year: number
  genre: string
  description: string
  likes: number
  reviews: { author: string; text: string }[]
  posterUrl: string
}

export type MoviePage = {
  movies: Movie[]
  page: string
}
