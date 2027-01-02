import { useState } from 'react'
import { LoaderCircle, RotateCcw, X } from 'lucide-react'
import type { Movie } from '@/catalogue/types'
import { trailerUrl } from '@/catalogue/mediaUrls'
import { Poster } from './Poster'

export function Playback({ movie, onClose }: { movie: Movie; onClose: () => void }) {
  const [attempt, setAttempt] = useState(0)
  const [loading, setLoading] = useState(true)
  const [failed, setFailed] = useState(false)

  const videoClass = loading ? 'poster trailer-video trailer-preparing' : 'poster trailer-video'

  function retry() {
    setFailed(false)
    setLoading(true)
    setAttempt(n => n + 1)
  }

  function handleError() {
    setFailed(true)
    setLoading(false)
  }

  return <>
    {failed ? <>
      <Poster movie={movie} />
      <div className="trailer-message" role="alert">
        <span>Couldn't load the trailer.</span>
        <button type="button" className="trailer-action" onClick={retry}>
          <RotateCcw />Retry
        </button>
      </div>
    </> : <>
      {loading && <Poster movie={movie} />}

      <video key={attempt} className={videoClass} src={trailerUrl(movie)}
        aria-label={movie.title + ' trailer'} controls autoPlay playsInline
        width="800" height="450" onCanPlay={() => setLoading(false)}
        onPlaying={() => setLoading(false)} onError={handleError} />

      {loading && (
        <div className="trailer-message trailer-loading" role="status">
          <LoaderCircle className="animate-spin" />Preparing trailer...
        </div>
      )}
    </>}

    <button type="button" className="trailer-close" aria-label="Show poster"
      title="Show poster" onClick={onClose}>
      <X />
    </button>
  </>
}
