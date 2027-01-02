export type User = { id: string; name: string; color: string }
export type Member = User & { pending: boolean; access: number | null; online: boolean }
export type Page = { id: string; name: string; preview: string | null; online: string[] }
export type Board = {
  id: string
  name: string
  ownerId: string
  access: number
  rights: number
  pending?: boolean
  expires: string | null
  pages: Page[]
  people: Member[]
  updated: string
}
export type Change = (action: string, data?: object) => Promise<{ id: string; token: string }>
