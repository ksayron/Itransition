import type * as Y from "yjs"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"

export type Shape = ReturnType<Editor["getSceneElements"]>[number]
export type Item = Y.UndoManager["undoStack"][number]
export type Edit = { title: string; ids: string[] }
export type Status = { connection: string; undo?: string; redo?: string }
export type CanvasControls = {
  run: (mode: "undo" | "redo") => void
  download: (name: string) => void
  locate: (id: string) => void
  follow: (id: string) => void
}
