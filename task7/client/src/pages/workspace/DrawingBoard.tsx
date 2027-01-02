import { useEffect, useRef, useState } from "react"
import { notify } from "@/lib/notifications"
import { type Board, type Change } from "@/types"
import { NameDialog } from "@/components/NameDialog"
import { documentForPage, type Model } from "@/drawing/document"
import { type CanvasControls, type Status } from "@/drawing/types"
import { Canvas } from "@/drawing/Canvas"
import { type WorkspaceProps } from "./types"
import { BoardToolbar } from "./BoardToolbar"
import { Share } from "./panels/Share"
import { Pages } from "./panels/Pages"
import { Ownership } from "./panels/Ownership"
import { History } from "./panels/History"

export function DrawingBoard({ board, change, me, id, profile }: WorkspaceProps & { board: Board; change: Change }) {
  const [selected, select] = useState(location.hash.slice(1))
  const [panel, show] = useState("")
  const [status, setStatus] = useState<Status>({ connection: "Connecting" })
  const [target, focus] = useState<{ element?: string | null; user?: string }>()

  const current = board.pages.find((p) => p.id === selected) ?? board.pages[0]
  const owner = board.ownerId === me.id
  const edit = !!(board.rights & 2)

  const models = useRef(new Map<string, Model>())
  const controls = useRef<CanvasControls | null>(null)
  const prev = useRef(board.rights)

  useEffect(() => {
    if (location.search === "?new") notify("Board created. Save a recovery link in Board ownership.")
    return () => {
      for (const m of models.current.values()) m.destroy()
    }
  }, [])

  useEffect(() => {
    if (prev.current !== board.rights) {
      notify(edit ? "Your permissions changed. You can edit." : "Your permissions changed. View only.")
      prev.current = board.rights
    }
    for (const [key, m] of models.current)
      if (!board.pages.some((p) => p.id === key)) {
        m.destroy()
        models.current.delete(key)
      }
    document.title = board.name + " · Task 7"
  }, [board])

  useEffect(() => {
    history.replaceState(null, "", "/board/" + id + "#" + current.id)
    select(current.id)
  }, [current.id])

  useEffect(() => {
    if (!target || status.connection !== "Connected") return
    if (target.element) controls.current?.locate(target.element)
    if (target.user) controls.current?.follow(target.user)
    focus(undefined)
  }, [status, target])

  if (!models.current.has(current.id)) models.current.set(current.id, documentForPage())

  function go(page: string, element?: string | null, user?: string) {
    if (current.id !== page) setStatus({ connection: "Connecting" })
    select(page)
    show("")
    focus({ element, user })
  }

  const close = () => show("")
  const download = () => controls.current?.download(board.name + " - " + current.name)
  const common = { board, change, close }

  return (
    <div className="workspace">
      <BoardToolbar
        board={board}
        me={me}
        current={current}
        owner={owner}
        edit={edit}
        status={status}
        controls={controls}
        profile={profile}
        show={show}
        go={go}
        download={download}
      />
      <div className="canvas" inert={status.connection !== "Connected"}>
        <Canvas
          key={current.id + edit}
          model={models.current.get(current.id)!}
          me={me}
          id={id}
          page={current.id}
          edit={edit}
          report={setStatus}
          controls={controls}
        />
      </div>
      {status.connection !== "Connected" && <div className="connecting">{status.connection}…</div>}
      {panel === "share" && <Share {...common} me={me} />}
      {panel === "pages" && <Pages {...common} current={current.id} go={go} />}
      {panel === "owner" && owner && <Ownership {...common} />}
      {panel === "history" && <History board={board} close={close} jump={go} />}
      {panel === "rename" && owner && (
        <NameDialog
          title="Rename board"
          close={close}
          initial={board.name}
          submit={(name) => change("rename", { name })}
        />
      )}
    </div>
  )
}
