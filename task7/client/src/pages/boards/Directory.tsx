import { useState } from "react"
import { Plus, LayoutGrid, List } from "lucide-react"
import { Button } from "@/components/ui/button"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Empty, EmptyTitle } from "@/components/ui/empty"
import { Face } from "@/components/Face"
import { NameDialog } from "@/components/NameDialog"
import { api } from "@/api/client"
import { boardUrl } from "@/lib/links"
import { useRefresh } from "@/hooks/useRefresh"
import { type User } from "@/types"
import { type Tile } from "./types"
import { BoardTile } from "./BoardTile"

export function Directory({
  me,
  profile,
  enter,
}: {
  me?: User
  profile: () => void
  enter: (fn: () => void) => void
}) {
  const { data, refresh, error } = useRefresh<Tile[]>("boards", 6000)
  const [filter, select] = useState("All boards")
  const [query, search] = useState("")
  const [sort, order] = useState("Last edited")
  const [list, switchView] = useState(true)
  const [create, add] = useState(false)
  const [rename, set] = useState<Tile>()

  const searchText = query.trim().toLowerCase()
  const boards = data?.filter((board) => {
    if (filter === "My boards" && board.ownerId !== me?.id) return false
    if (filter === "Recent" && !board.visited) return false
    return board.name.toLowerCase().includes(searchText)
  })

  boards?.sort((a, b) => {
    if (sort === "Name") return a.name.localeCompare(b.name)
    if (sort === "Created") return b.created.localeCompare(a.created)
    if (filter === "Recent") return (b.visited ?? "").localeCompare(a.visited ?? "")
    return b.updated.localeCompare(a.updated)
  })

  const start = () => enter(() => add(true))

  return (
    <>
      <main className="directory">
        <header className="between">
          <h1>Boards</h1>
          <div className="cluster">
            <Button variant="ghost" onClick={profile}>
              {me && <Face user={me} />}
              <span className="truncate max-w-24 sm:max-w-40">{me?.name ?? "Set nickname"}</span>
            </Button>
            <Button onClick={start}>
              <Plus data-icon="inline-start" />
              New board
            </Button>
          </div>
        </header>
        <div className="tools between">
          <Tabs value={filter} onValueChange={(v) => select(String(v))}>
            <TabsList aria-label="Filter boards">
              {["All boards", "My boards", "Recent"].map((t) => (
                <TabsTrigger key={t} value={t}>
                  {t}
                </TabsTrigger>
              ))}
            </TabsList>
          </Tabs>
          <div className="cluster">
            <Input
              aria-label="Search boards"
              placeholder="Search boards"
              type="search"
              value={query}
              onChange={(e) => search(e.target.value)}
            />
            <NativeSelect aria-label="Sort boards" value={sort} onChange={(e) => order(e.target.value)}>
              {["Last edited", "Created", "Name"].map((s) => (
                <NativeSelectOption key={s}>{s}</NativeSelectOption>
              ))}
            </NativeSelect>
            <Button
              variant="outline"
              aria-label={list ? "Grid view" : "List view"}
              size="icon"
              onClick={() => switchView(!list)}
            >
              {list ? <LayoutGrid /> : <List />}
            </Button>
          </div>
        </div>
        {error && <p role="alert">{error}</p>}
        {!boards ? (
          !error && <Skeleton className="h-20" />
        ) : boards.length === 0 ? (
          <Empty>
            <EmptyTitle>
              {query ? "No matching boards" : filter === "Recent" ? "No recent boards" : "No boards yet"}
            </EmptyTitle>
            {query && (
              <Button variant="outline" onClick={() => search("")}>
                Clear search
              </Button>
            )}
          </Empty>
        ) : (
          <ul className={list ? "rows" : "tiles"}>
            {boards.map((b) => (
              <BoardTile
                key={b.id}
                b={b}
                me={me}
                open={() => enter(() => location.assign(boardUrl(b.id)))}
                rename={() => set(b)}
              />
            ))}
          </ul>
        )}
      </main>
      {create && (
        <NameDialog
          title="New board"
          create
          close={() => add(false)}
          ok="Create board"
          submit={async (name, access) => {
            const { id } = await api<{ id: string }>("boards", { name, access })
            location.assign(boardUrl(id) + "?new")
          }}
        />
      )}
      {rename && (
        <NameDialog
          title="Rename board"
          initial={rename.name}
          close={() => set(undefined)}
          submit={async (name) => {
            await api("boards/" + rename.id + "/rename", { name })
            await refresh()
          }}
        />
      )}
    </>
  )
}
