import { useEffect, useState } from "react"
import { sceneCoordsToViewportCoords } from "@excalidraw/excalidraw"
import { MousePointer2 } from "lucide-react"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"

export function Pointers({ editor }: { editor: Editor }) {
  const [state, render] = useState(editor.getAppState())
  useEffect(() => editor.onChange((_, next) => render(next)), [editor])

  return (
    <div className="pointers" aria-hidden="true">
      {Array.from(state.collaborators, ([id, peer]) => {
        if (!peer.pointer) return null
        const { x, y } = sceneCoordsToViewportCoords(
          { sceneX: peer.pointer.x, sceneY: peer.pointer.y },
          state,
        )
        const color = peer.color?.stroke ?? "#333"
        return (
          <div
            key={id}
            style={{
              transform:
                "translate(" + (x - state.offsetLeft - 3) + "px," + (y - state.offsetTop - 3) + "px)",
            }}
          >
            <MousePointer2 size={21} color="white" fill={color} />
            <span style={{ backgroundColor: color }}>{peer.username}</span>
          </div>
        )
      })}
    </div>
  )
}
