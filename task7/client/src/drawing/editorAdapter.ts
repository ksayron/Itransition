import type * as Y from "yjs"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"
import { type ExcalidrawBinding } from "@timephy/y-excalidraw"

export function createEditorAdapter(
  editor: Editor, doc: Y.Doc, getBinding: () => ExcalidrawBinding | undefined,
): Editor {
  return {
    ...editor,
    updateScene(scene) {
      if (scene.collaborators) {
        const peers = new Map(scene.collaborators)
        for (const key of peers.keys()) {
          if (key === String(doc.clientID)) {
            peers.delete(key)
          }
        }

        for (const [key, peer] of peers) {
          if (peer.pointer) {
            peers.set(key, { ...peer, pointer: { ...peer.pointer, renderCursor: false } })
          }
        }

        scene = { ...scene, collaborators: peers }
      }
      editor.updateScene(scene)

      const binding = getBinding()
      if (binding && scene.elements) {
        const versions = new Map(scene.elements.map((s) => [s.id, s.version]))
        for (const known of binding.lastKnownElements)
          known.version = versions.get(known.id) ?? known.version
      }
    },
  }
}
