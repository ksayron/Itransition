import { type Board, type Change } from "@/types"

export type PanelProps = { board: Board; change: Change; close: () => void }
