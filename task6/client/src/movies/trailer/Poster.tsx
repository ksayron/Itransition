import type { Movie } from '@/catalogue/types'
import { posterUrl } from '@/catalogue/mediaUrls'

export function Poster({ movie }: { movie: Movie }) {
  return <img className="poster" src={posterUrl(movie)} alt={movie.title}
    width="800" height="450" loading="lazy" />
}
