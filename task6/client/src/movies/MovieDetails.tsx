import { Heart, MessageSquare } from 'lucide-react'
import type { Movie } from '@/catalogue/types'

export function MovieDetails({ movie }: { movie: Movie }) {
  return <div className="details">
    <p>{movie.description}</p>
    <div className="counts">
      <span><Heart /> {movie.likes} {movie.likes === 1 ? 'like' : 'likes'}</span>
      <span><MessageSquare /> {movie.reviews.length} {movie.reviews.length === 1 ? 'review' : 'reviews'}</span>
    </div>
    {!movie.reviews.length && <p className="empty">No reviews yet.</p>}
    {movie.reviews.map(review => <div className="review" key={review.author}>
      <strong>{review.author}</strong><p>{review.text}</p>
    </div>)}
  </div>
}
