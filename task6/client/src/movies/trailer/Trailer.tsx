import { Play } from 'lucide-react'
import type { Movie } from '@/catalogue/types'
import { Poster } from './Poster'
import { Playback } from './Playback'

type Props = {
  movie: Movie
  active: boolean
  onPlay: () => void
  onClose: () => void
}

export function Trailer({ movie, active, onPlay, onClose }: Props) {
  return <div className="trailer-preview">
    {active ? <Playback key={movie.id} movie={movie} onClose={onClose} /> : <>
      <Poster movie={movie} />
      <button type="button" className="trailer-play" onClick={onPlay}
        aria-label={'Play trailer: ' + movie.title}>
        <Play fill="currentColor" />Play
      </button>
    </>}
  </div>
}
