import * as Y from "yjs"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"
import { type User } from "@/types"
import { type Status } from "./types"
import { createPersonalHistory } from "./personalHistory"
import { connectDrawing } from "./connect"

export function documentForPage() {
  const doc = new Y.Doc()
  const personal = createPersonalHistory(doc.getArray<Y.Map<unknown>>("elements"))

  function connect(
    editor: Editor, board: string, page: string, user: User,
    editable: boolean, report: (s: Status) => void,
  ) {
    return connectDrawing(doc, personal, editor, board, page, user, editable, report)
  }

  return { connect, destroy: () => doc.destroy() }
}

export type Model = ReturnType<typeof documentForPage>
