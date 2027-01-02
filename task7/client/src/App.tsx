import { lazy, Suspense, useState } from "react"
import { Button } from "@/components/ui/button"
import { api } from "@/api/client"
import { Modal } from "@/components/Modal"
import { Profile } from "@/components/Profile"
import { Directory } from "@/pages/boards/Directory"
import { useRefresh } from "@/hooks/useRefresh"
import { type User } from "@/types"

const Workspace = lazy(() => import("@/pages/workspace/Workspace"))
const boardId = location.pathname.match(/^\/board\/([a-f0-9-]{36})/i)?.[1]
const recovery = new URLSearchParams(location.hash.slice(1)).get("recover")
if (recovery) history.replaceState(null, "", location.pathname)
window.addEventListener("hashchange", () => {
  if (location.hash.startsWith("#recover=")) location.reload()
})

export function App() {
  const { data, error, refresh } = useRefresh<{ guest: User | null }>("me", 30000)
  const [profile, set] = useState(false)
  const me = data?.guest ?? undefined
  const [continueTo, next] = useState<(() => void) | null>(null)
  const [restore, showRestore] = useState(!!recovery)
  const [message, setMessage] = useState("")

  function enter(fn: () => void) {
    if (me) fn()
    else {
      next(() => fn)
      set(true)
    }
  }

  function close() {
    if (boardId && !me) location.assign("/")
    set(false)
    next(null)
  }

  if (!data) return <div className="center">{error || "Loading…"}</div>
  return (
    <>
      {boardId ? (
        !me || restore ? (
          <div className="center">Task 7</div>
        ) : (
          <Suspense fallback={<div className="center">Opening board…</div>}>
            <Workspace id={boardId} me={me} profile={() => set(true)} />
          </Suspense>
        )
      ) : (
        <Directory me={me} enter={enter} profile={() => set(true)} />
      )}
      {(profile || (!me && boardId)) && (
        <Profile
          me={me}
          close={close}
          save={async () => {
            await refresh()
            set(false)
            continueTo?.()
            next(null)
          }}
        />
      )}
      {me && restore && boardId && (
        <Modal title="Recover board ownership?" close={() => showRestore(false)}>
          <p>
            Transfer ownership of this board to {me.name} in this browser. The previous owner will lose owner
            privileges and the recovery link will expire.
          </p>
          {message && <p role="alert">{message}</p>}
          <Button
            onClick={async () => {
              try {
                await api("boards/" + boardId + "/recover", { token: recovery })
                showRestore(false)
              } catch (e) {
                setMessage((e as Error).message)
              }
            }}
          >
            Recover ownership
          </Button>
        </Modal>
      )}
    </>
  )
}
