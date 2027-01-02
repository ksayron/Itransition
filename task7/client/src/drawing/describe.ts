import { type Shape, type Edit } from "./types"

export function describe(before: Map<string, Shape>, after: Map<string, Shape>): Edit {
  const created = [...after.values()].filter((s) => !before.has(s.id))
  const removed = [...before.values()].filter((s) => !after.has(s.id))
  const changed = [...after.values()].filter(
    (s) => before.has(s.id) && s.version !== before.get(s.id)?.version,
  )

  const all = [...created, ...removed, ...changed]
  const shape = all[0]
  if (!shape) return { title: "Edit drawing", ids: [] }

  const old = before.get(shape.id)
  let kind: string = shape.type
  if (shape.type === "freedraw") {
    kind = "stroke"
  } else if (shape.type === "ellipse" && shape.width === shape.height) {
    kind = "circle"
  }

  let verb = "Edit"
  if (created.length) {
    verb = "Create"
  } else if (removed.length) {
    verb = "Delete"
  } else if (!old || old.width !== shape.width || old.height !== shape.height) {
    verb = "Resize"
  } else if (old.x !== shape.x || old.y !== shape.y) {
    verb = "Move"
  } else if (old.angle !== shape.angle) {
    verb = "Rotate"
  }
  const label = all.length > 1 ? all.length + " elements" : kind

  return { title: verb + " " + label, ids: all.map((s) => s.id) }
}
