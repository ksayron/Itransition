import { useQuery } from '@tanstack/react-query'
import { movies } from '@/catalogue/api'
import type { Settings } from '@/catalogue/types'
import type { Selection } from '../Selection'
import { Failure, Loading } from '../Feedback'
import { ExportDialog } from './ExportDialog'
import { MovieRow } from './MovieRow'
import { Pagination } from './Pagination'

type TableProps = Selection & {
  settings: Settings
  page: string
  go: (page: string) => void
}

export function MovieTable({ settings, page, go, ...selection }: TableProps) {
  const query = useQuery(movies(settings, page))
  if (query.isError) return <Failure retry={query.refetch} />
  if (!query.data) return <Loading />

  const films = query.data.movies
  const firstMovie = films[0]
  const lastMovie = films.at(-1)!
  const indexWidth = lastMovie.index.length > 4 ? { width: 'min(24ch, 22%)' } : undefined

  return <>
    <div className="table-box">
      <table>
        <caption className="sr-only">Movies, page {page}</caption>
        <thead>
          <tr>
            <th scope="col" style={indexWidth}>#</th>
            <th scope="col">Title</th>
            <th scope="col">Actors</th>
            <th scope="col">Year</th>
            <th scope="col">Genre</th>
            <th scope="col"><span className="sr-only">Details</span></th>
          </tr>
        </thead>
        <tbody>
          {films.map(movie => <MovieRow key={movie.id} movie={movie} {...selection} />)}
        </tbody>
      </table>
    </div>

    <div className="pagination">
      <div className="export-controls">
        <span role="status">Movies {firstMovie.index}-{lastMovie.index}</span>
        <ExportDialog key={firstMovie.id} films={films} page={page} />
      </div>
      <Pagination key={page} page={page} go={go} />
    </div>
  </>
}
