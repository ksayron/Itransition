import { type Board, type Page } from "@/types"

export type Tile = Pick<Board, "id" | "name" | "access" | "updated" | "ownerId" | "rights"> & {
  owner: string
  count: number
  first: Page
  online: number
  visited?: string
  created: string
}
