import type { Catalogue } from './types'

export function mean(raw: string) {
  const n = raw.replace(',', '.')
  return /^(?:\d+(?:\.\d*)?|\.\d+)$/.test(n) && Number(n) <= 10 ? n : null
}

export function validSeed(text: string) {
  return /^\d+$/.test(text) && BigInt(text) <= 18446744073709551615n
}

export function initial(meta: Catalogue) {
  const query = new URLSearchParams(location.search)
  const { locale, seed, likes, reviews } = meta.defaults
  const defaults = { locale, seed, likes: String(likes), reviews: String(reviews) }
  const override = query.get('seed') ?? ''
  const page = query.get('page') ?? ''
  return {
    defaults,
    settings: {
      locale: meta.locales.find(item => item.locale === query.get('locale'))?.locale ?? locale,
      seed: validSeed(override) ? BigInt(override).toString() : seed,
      likes: mean(query.get('likes') ?? '') ?? defaults.likes,
      reviews: mean(query.get('reviews') ?? '') ?? defaults.reviews,
    },
    page: /^\d+$/.test(page) && BigInt(page) > 0n ? String(BigInt(page)) : '1',
    gallery: query.get('view') === 'gallery',
  }
}
