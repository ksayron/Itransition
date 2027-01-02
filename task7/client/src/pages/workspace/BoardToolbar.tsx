import { type RefObject } from "react"
import { ArrowLeft, ChevronDown, Download, History as Clock, Layers, LockKeyhole, Redo2, Undo2, Users, CloudCheck } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Badge } from "@/components/ui/badge"
import { Tooltip, TooltipTrigger, TooltipContent, TooltipProvider } from "@/components/ui/tooltip"
import { Options } from "@/components/Options"
import { Face } from "@/components/Face"
import { boardUrl, copy } from "@/lib/links"
import { type Board, type User, type Page } from "@/types"
import { type CanvasControls, type Status } from "@/drawing/types"

export function BoardToolbar({
  board, me, current, owner, edit, status, controls, profile, show, go, download,
}: {
  board: Board
  me: User
  current: Page
  owner: boolean
  edit: boolean
  status: Status
  controls: RefObject<CanvasControls | null>
  profile: () => void
  show: (panel: string) => void
  go: (page: string, element?: string | null, user?: string) => void
  download: () => void
}) {
  const id = board.id
  const online = board.people.filter((u) => u.online && u.id !== me.id)
  const count = board.people.filter((u) => u.pending).length

  return (
    <header className="bar">
      <Button
        size="icon"
        variant="ghost"
        aria-label="All boards"
        title="All boards"
        onClick={() => location.assign("/")}
      >
        <ArrowLeft />
      </Button>
      <div className="bar-title">
        {board.access === 0 && <LockKeyhole className="shrink-0" size={13} aria-label="Restricted" />}
        <span className="truncate">{board.name}</span>
      </div>
      <Options
        label="Board options"
        items={{
          ...(owner
            ? { "Rename board": () => show("rename"), "Board ownership": () => show("owner") }
            : {}),
          "Copy link": () => copy(boardUrl(id)),
          "Export JPEG": download,
          "Guest profile": profile,
        }}
      />
      <span className="divider" />
      <Button className="pages-btn" variant="outline" aria-label="Pages" onClick={() => show("pages")}>
        <Layers />
        <span className="truncate">{current.name}</span>
        <ChevronDown />
      </Button>
      <div className="spacer" />
      {edit ? (
        <TooltipProvider delay={350}>
          <div className="undo">
            {(["undo", "redo"] as const).map((mode) => {
              const title =
                (mode === "undo" ? "Undo" : "Redo") +
                (status[mode] ? " · " + status[mode] : "") +
                (mode === "undo" ? " (Ctrl+Z)" : " (Ctrl+Shift+Z)")
              return (
                <Tooltip key={mode}>
                  <TooltipTrigger
                    render={
                      <Button
                        size="icon"
                        variant="ghost"
                        aria-label={title}
                        disabled={!status[mode]}
                        onClick={() => controls.current?.run(mode)}
                      />
                    }
                  >
                    {mode === "undo" ? <Undo2 /> : <Redo2 />}
                  </TooltipTrigger>
                  <TooltipContent side="bottom">{title}</TooltipContent>
                </Tooltip>
              )
            })}
          </div>
        </TooltipProvider>
      ) : (
        <Badge variant="secondary">View only</Badge>
      )}
      <span className="sync-state" title={status.connection}>
        {status.connection === "Connected" ? <CloudCheck size={16} /> : status.connection + "…"}
      </span>
      <Button
        variant="ghost"
        className="download"
        size="icon"
        aria-label="Export JPEG"
        title="Export JPEG"
        onClick={download}
      >
        <Download />
      </Button>
      <Button
        variant="ghost"
        size="icon"
        aria-label="History"
        title="Activity history"
        onClick={() => show("history")}
      >
        <Clock />
      </Button>
      <span className="divider" />
      <div className="avatars">
        {online.slice(0, 4).map((u) => (
          <button
            key={u.id}
            title={"Go to " + u.name}
            onClick={() =>
              go(board.pages.find((p) => p.online.includes(u.id))?.id ?? current.id, null, u.id)
            }
          >
            <Face user={u} />
          </button>
        ))}
        <button title={"Guest profile · " + me.name} onClick={profile}>
          <Face user={me} />
        </button>
      </div>
      <Button aria-label="Share" onClick={() => show("share")}>
        <Users />
        <span className="share-label">Share</span>
        {count > 0 && " " + count}
      </Button>
    </header>
  )
}
