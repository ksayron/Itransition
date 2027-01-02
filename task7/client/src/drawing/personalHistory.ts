import * as Y from "yjs"
import { type Shape, type Item, type Edit } from "./types"
import { describe } from "./describe"

export function createPersonalHistory(shapes: Y.Array<Y.Map<unknown>>) {
  const history = new Y.UndoManager(shapes, { trackedOrigins: new Set(), captureTimeout: 650 })
  const snapshot = () =>
    new Map(
      shapes.toArray().map((entry) => {
        const el = entry.get("el") as Shape
        return [el.id, el]
      }),
    )

  let previous = snapshot()
  let edit: Edit
  const state: { reversing?: Edit } = {}
  const meta = (item?: Item): Edit | undefined => item?.meta.get("edit")

  shapes.observeDeep((_, tx) => {
    const current = snapshot()
    edit = describe(previous, current)
    previous = current

    if (tx.local) return

    const touched = new Set(edit.ids)
    for (const stack of [history.undoStack, history.redoStack]) {
      for (let i = stack.length - 1; i >= 0; i--) {
        const action = meta(stack[i])
        if (action?.ids.some((id) => touched.has(id))) {
          stack.splice(i, 1)
        }
      }
    }
    history.stopCapturing()
  })

  history.on("stack-item-added", ({ stackItem }) => stackItem.meta.set("edit", state.reversing ?? edit))
  history.on("stack-item-updated", ({ stackItem }) => {
    const action = meta(stackItem)!
    action.ids = [...new Set([...action.ids, ...edit.ids])]
  })

  return { history, meta, state }
}

export type PersonalHistory = ReturnType<typeof createPersonalHistory>
