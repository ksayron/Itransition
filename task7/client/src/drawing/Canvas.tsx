import { useEffect, useRef, useState, type RefObject } from "react"
import { Excalidraw, FONT_FAMILY, MainMenu } from "@excalidraw/excalidraw"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"
import "@excalidraw/excalidraw/index.css"
import { type User } from "@/types"
import { Pointers } from "./Pointers"
import { type Model } from "./document"
import { type CanvasControls, type Status } from "./types"

export function Canvas({
  model,
  me,
  id,
  page,
  edit,
  report,
  controls,
}: {
  model: Model
  me: User
  id: string
  page: string
  edit: boolean
  report: (s: Status) => void
  controls: RefObject<CanvasControls | null>
}) {
  const [editor, set] = useState<Editor>()
  const client = useRef<ReturnType<Model["connect"]> | null>(null)

  useEffect(() => {
    if (!editor) return
    const conn = model.connect(editor, id, page, me, edit, report)
    client.current = conn
    controls.current = conn
    return () => {
      conn.close()
      client.current = null
      controls.current = null
    }
  }, [editor, model, id, page, me.name, me.color, edit])

  return (
    <>
      <Excalidraw
        excalidrawAPI={set}
        autoFocus
        viewModeEnabled={!edit}
        theme="light"
        initialData={{
          appState: {
            currentItemRoughness: 0,
            currentItemFontFamily: FONT_FAMILY.Helvetica,
            currentItemStrokeColor: "#181818",
          },
        }}
        onPointerUpdate={(v) => client.current?.pointer(v)}
        UIOptions={{
          canvasActions: {
            loadScene: false,
            saveToActiveFile: false,
            changeViewBackgroundColor: false,
            toggleTheme: false,
            clearCanvas: false,
            export: false,
          },
        }}
      >
        <MainMenu>
          <MainMenu.DefaultItems.SearchMenu />
          <MainMenu.DefaultItems.CommandPalette />
          <MainMenu.DefaultItems.SaveAsImage />
          <MainMenu.DefaultItems.Help />
        </MainMenu>
      </Excalidraw>
      {editor && <Pointers editor={editor} />}
    </>
  )
}
