import { useState } from "react"
import { ChevronRight } from "lucide-react"
import { Button } from "@/components/ui/button"
import { NativeSelect, NativeSelectOption as Opt } from "@/components/ui/native-select"
import { Sheet, SheetTitle, SheetContent, SheetHeader } from "@/components/ui/sheet"
import { Face } from "@/components/Face"
import { useRefresh } from "@/hooks/useRefresh"
import { type User, type Board } from "@/types"

type Event = {
  id: number
  actor: User
  at: string
  title: string
  pageName: string | null
  pageId: string | null
  element: string | null
}
export function History({
  board,
  close,
  jump,
}: {
  board: Board
  close: () => void
  jump: (page: string, id: string | null) => void
}) {
  const url = "boards/" + board.id + "/history"
  const [before, more] = useState<number>()
  const { data, error } = useRefresh<Event[]>(url + (before ? "?before=" + before : ""), 3000)
  const [person, who] = useState("")
  const [page, where] = useState("")

  const events = data?.filter((e) => (!person || person === e.actor.id) && (!page || page === e.pageId))
  return (
    <Sheet
      open
      onOpenChange={(v) => {
        if (!v) close()
      }}
    >
      <SheetContent>
        <SheetHeader>
          <SheetTitle>Activity</SheetTitle>
        </SheetHeader>
        <div className="cluster px-4">
          <NativeSelect aria-label="Page filter" value={page} onChange={(e) => where(e.target.value)}>
            <Opt value="">All pages</Opt>
            {board.pages.map((p) => (
              <Opt value={p.id} key={p.id}>
                {p.name}
              </Opt>
            ))}
          </NativeSelect>
          <NativeSelect aria-label="Guest filter" value={person} onChange={(e) => who(e.target.value)}>
            <Opt value="">Everyone</Opt>
            {Array.from(new Map(data?.map((e) => [e.actor.id, e.actor])).values()).map((u) => (
              <Opt value={u.id} key={u.id}>
                {u.name}
              </Opt>
            ))}
          </NativeSelect>
        </div>
        <div className="panel-scroll">
          {before && (
            <Button variant="link" onClick={() => more(undefined)}>
              Latest activity
            </Button>
          )}
          {error || (events?.length === 0 && <p>No matching activity.</p>)}
          {events?.map((e) => {
            const exists = board.pages.some((p) => p.id === e.pageId)
            return (
              <button
                className="event"
                key={e.id}
                disabled={!exists}
                onClick={() => jump(e.pageId!, e.element)}
              >
                <Face user={e.actor} />
                <span className="flex-1 min-w-0">
                  <span className="between">
                    <b className="truncate">{e.actor.name}</b>
                    <small>
                      {new Date(e.at).toLocaleString("en-GB", {
                        month: "short",
                        day: "numeric",
                        hour: "2-digit",
                        minute: "2-digit",
                      })}
                    </small>
                  </span>
                  <span className="block">{e.title}</span>
                  <small>{e.pageName}</small>
                </span>
                {exists && <ChevronRight size={14} />}
              </button>
            )
          })}
          {data?.length === 100 && (
            <Button variant="link" onClick={() => more(data.at(-1)!.id)}>
              Older activity
            </Button>
          )}
        </div>
      </SheetContent>
    </Sheet>
  )
}
