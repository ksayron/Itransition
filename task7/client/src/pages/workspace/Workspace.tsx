import { useEffect } from "react"
import { LockKeyhole } from "lucide-react"
import { Button } from "@/components/ui/button"
import { api } from "@/api/client"
import { useRefresh } from "@/hooks/useRefresh"
import { failure } from "@/lib/notifications"
import { type Board, type Change } from "@/types"
import { DrawingBoard } from "./DrawingBoard"
import { type WorkspaceProps } from "./types"
import "@/workspace.css"

export default function Workspace(props: WorkspaceProps) {
  const { id } = props
  const { data: board, error, refresh } = useRefresh<Board>("boards/" + id, 2200)

  const change: Change = async (action, body = {}) => {
    const result = await api<Awaited<ReturnType<Change>>>("boards/" + id + "/" + action, body)
    await refresh()
    return result
  }

  useEffect(() => {
    if (!board?.rights) return
    api("boards/" + id + "/visit", {})
      .then(refresh)
      .catch(failure)
  }, [!!board?.rights])

  if (!board)
    return (
      <div className="center">
        {error || "Opening board…"}
        <a href="/">All boards</a>
      </div>
    )

  if (!board.rights)
    return (
      <div className="center">
        <LockKeyhole />
        <h2>You need access</h2>
        <p>
          {board.pending
            ? "Request sent. This board will open once you’re approved."
            : "Ask a board manager to let you in."}
        </p>
        {!board.pending && <Button onClick={() => change("request").catch(failure)}>Request access</Button>}
        <a href="/">Back to boards</a>
      </div>
    )
  return <DrawingBoard {...props} board={board} change={change} />
}
