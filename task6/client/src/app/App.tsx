import { useQuery } from '@tanstack/react-query'
import { get } from '@/catalogue/api'
import type { Catalogue } from '@/catalogue/types'
import { Failure, Loading } from '@/movies/Feedback'
import { CatalogueView } from './CatalogueView'

export function App() {
  const query = useQuery({
    queryKey: ['catalogue'],
    queryFn: ({ signal }) => get<Catalogue>('/api/catalogue', signal),
  })
  if (query.isError) return <Failure retry={query.refetch} />
  if (!query.data) return <Loading />
  return <CatalogueView meta={query.data} />
}
