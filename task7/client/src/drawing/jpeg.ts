import { exportToCanvas } from "@excalidraw/excalidraw"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"

export async function jpeg(editor: Editor, small: boolean) {
  const elements = editor.getSceneElements()
  if (!elements.length) {
    const c = document.createElement("canvas")
    c.width = small ? 400 : 1600
    c.height = small ? 240 : 960
    const ctx = c.getContext("2d")!
    ctx.fillStyle = "white"
    ctx.fillRect(0, 0, c.width, c.height)
    return c.toDataURL("image/jpeg")
  }
  const canvas = await exportToCanvas({
    elements,
    files: editor.getFiles(),
    appState: { exportBackground: true, viewBackgroundColor: "#ffffff" },
    maxWidthOrHeight: small ? 480 : 2400,
    exportPadding: 28,
  })
  return canvas.toDataURL("image/jpeg", small ? 0.78 : 0.95)
}
