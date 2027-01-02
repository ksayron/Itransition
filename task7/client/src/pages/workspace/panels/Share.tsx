import { Check, Link2 } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Badge } from "@/components/ui/badge"
import { Separator } from "@/components/ui/separator"
import { Face } from "@/components/Face"
import { General, defaults } from "@/components/GeneralAccess"
import { Modal } from "@/components/Modal"
import { boardUrl, copy } from "@/lib/links"
import { failure } from "@/lib/notifications"
import { type User } from "@/types"
import { Role, roles } from "./Role"
import { type PanelProps } from "./types"

export function Share({ board, change, close, me }: { me: User } & PanelProps) {
  const manage = !!(board.rights & 8)
  const pending = board.people.filter((p) => p.pending)

  return (
    <Modal title="Share board" close={close} wide>
      <div className="between">
        <span className="truncate">{boardUrl(board.id)}</span>
        <Button variant="outline" onClick={() => copy(boardUrl(board.id))}>
          <Link2 />
          Copy link
        </Button>
      </div>
      {manage ? (
        <General value={board.access} change={(access) => change("access", { access }).catch(failure)} />
      ) : (
        <p>{defaults[board.access]}</p>
      )}
      {pending.length > 0 && (
        <>
          <Separator />
          <strong>Access requests</strong>
          {pending.map((p) => (
            <div key={p.id} className="cluster">
              <Face user={p} />
              <span className="flex-1 truncate">{p.name}</span>
              <Button
                variant="outline"
                onClick={() => change("role", { user: p.id, access: 0 }).catch(failure)}
              >
                Decline
              </Button>
              <Button onClick={() => change("role", { user: p.id, access: 1 }).catch(failure)}>
                <Check />
                Allow view
              </Button>
            </div>
          ))}
        </>
      )}
      <Separator />
      <strong>{manage ? "People on this board" : "Participants"}</strong>
      <div className="grid gap-3">
        {board.people
          .filter((p) => !p.pending)
          .map((p) => (
            <div key={p.id} className="cluster">
              <Face user={p} />
              <div className="min-w-0 flex-1">
                <div className="truncate">
                  {p.name}
                  {p.id === me.id ? " (you)" : ""}
                </div>
                <small>
                  {p.online ? "Online" : "Offline"} · #{p.id.slice(0, 5)}
                </small>
              </div>
              {board.ownerId === p.id ? (
                <Badge>Owner</Badge>
              ) : manage && p.id !== me.id ? (
                <Role person={p} change={change} />
              ) : p.id === me.id ? (
                <Badge variant="outline">{roles[board.rights] || "Custom"}</Badge>
              ) : null}
            </div>
          ))}
      </div>
    </Modal>
  )
}
