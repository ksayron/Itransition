import { LockKeyhole } from "lucide-react"
import { Preview } from "@/components/Preview"
import { Options } from "@/components/Options"
import { boardUrl, copy } from "@/lib/links"
import { type User } from "@/types"
import { type Tile } from "./types"

function when(value: string) {
  const min = Math.floor((Date.now() - Date.parse(value)) / 60000)
  if (min < 1) return "Just now"
  if (min < 60) return min + " min ago"
  if (min < 1440) return Math.floor(min / 60) + "h ago"
  return new Date(value).toLocaleDateString("en", { month: "short", day: "numeric" })
}

export function BoardTile({ b, me, open, rename }: {
  b: Tile
  me?: User
  open: () => void
  rename: () => void
}) {
  return (
    <li className="board">
      <button className="open-board" onClick={open}>
        <Preview page={b.first} />
        <span className="min-w-0">
          <span className="cluster font-medium">
            {b.access === 0 && <LockKeyhole className="shrink-0" size={13} aria-label="Restricted" />}
            <span className="truncate">{b.name}</span>
          </span>
          <small className="block truncate">
            {b.ownerId === me?.id ? "You" : b.owner} · {when(b.updated)}
          </small>
        </span>
      </button>
      <small>
        {b.count} {b.count === 1 ? "page" : "pages"}
        {b.online > 0 && " · " + b.online + " online"}
        {!(b.rights & 2) && " · View only"}
      </small>
      <Options
        label={"Options for " + b.name}
        items={{
          "Copy link": () => copy(boardUrl(b.id)),
          ...(me?.id === b.ownerId ? { Rename: rename } : {}),
        }}
      />
    </li>
  )
}
