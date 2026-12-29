import { useCallback, useEffect, useRef, useState } from "react"
import { useNavigate } from "react-router-dom"
import {
  ArrowDown,
  ArrowUp,
  ArrowUpDown,
  Check,
  CircleDashed,
  Eraser,
  LockKeyhole,
  LockKeyholeOpen,
  LogOut,
  RefreshCw,
  Search,
  Trash2,
  type LucideIcon,
} from "lucide-react"
import Activity from "./Activity"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Badge } from "@/components/ui/badge"
import { Input } from "@/components/ui/input"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { toast } from "@/components/ui/toast"
import { Notice } from "./Auth"
import { explain, getDirectory, logout, runCommand, type User, type Command } from "./api"

const actions: { id: Command; title: string; Icon: LucideIcon; past: string }[] = [
  { id: "block", title: "Block selected users", Icon: LockKeyhole, past: "blocked" },
  { id: "unblock", title: "Unblock selected users", Icon: LockKeyholeOpen, past: "unblocked" },
  { id: "delete", title: "Delete selected users", Icon: Trash2, past: "deleted" },
  {
    id: "delete-unverified",
    title: "Delete selected users with unverified emails",
    Icon: Eraser,
    past: "deleted",
  },
]
const columns = { name: "Name", email: "Email", status: "Status", lastLoginAt: "Last login" }
type Sort = keyof typeof columns
type Snapshot = Awaited<ReturnType<typeof getDirectory>>

function status(user: User) {
  return user.blocked ? "Blocked" : user.emailConfirmed ? "Active" : "Unverified"
}

function relative(value: string) {
  const seconds = Math.floor((Date.now() - Date.parse(value)) / 1000)
  if (seconds < 60) return "Just now"
  const mins = Math.floor(seconds / 60)
  if (mins < 60) return mins + " min ago"
  if (mins < 1440) return Math.floor(mins / 60) + " hr ago"
  return new Date(value).toLocaleDateString("en", { month: "short", day: "numeric", year: "numeric" })
}

function LastLogin({ value }: { value: string | null }) {
  if (!value) return <span className="muted">Never</span>
  return (
    <Tooltip>
      <TooltipTrigger render={<time tabIndex={0} dateTime={value} />}>{relative(value)}</TooltipTrigger>
      <TooltipContent>{new Date(value).toLocaleString("en")}</TooltipContent>
    </Tooltip>
  )
}

export default function Users() {
  const navigate = useNavigate()
  const [data, setData] = useState<Snapshot>()
  const [error, setError] = useState("")
  const [busy, setBusy] = useState(false)
  const [filter, setFilter] = useState("")
  const [checked, setChecked] = useState(new Set<string>())
  const [sort, setSort] = useState<Sort>("lastLoginAt")
  const [desc, setDesc] = useState(true)
  const version = useRef(0)

  const load = useCallback(async () => {
    const id = ++version.current
    try {
      const next = await getDirectory()
      if (id !== version.current) return
      setData(next)
      setChecked((prev) => new Set(next.users.filter((u) => prev.has(u.id)).map((u) => u.id)))
      setError("")
    } catch (e) {
      if (id === version.current) setError(explain(e))
    }
  }, [])

  useEffect(() => {
    document.title = "Users · Task 5"
    void load()
    const timer = setInterval(() => {
      if (!document.hidden) void load()
    }, 60000)
    window.addEventListener("focus", load)
    return () => {
      ++version.current
      clearInterval(timer)
      window.removeEventListener("focus", load)
    }
  }, [load])

  const me = data?.users.find((u) => u.id === data.me)
  const query = filter.trim().toLowerCase()
  const rows = (data?.users ?? []).filter((u) => (u.name + " " + u.email).toLowerCase().includes(query))
  rows.sort((a, b) => {
    const left = sort === "status" ? status(a) : a[sort]
    const right = sort === "status" ? status(b) : b[sort]
    if (left === right) return a.id.localeCompare(b.id)
    if (!left || !right) return !left ? 1 : -1
    const diff =
      sort === "lastLoginAt"
        ? Date.parse(left) - Date.parse(right)
        : left.localeCompare(right, "en", { sensitivity: "base" })
    return desc ? -diff : diff
  })
  const selected = rows.filter((u) => checked.has(u.id))
  const all = rows.length > 0 && selected.length === rows.length
  const canRun = (id: Command) =>
    selected.some((u) =>
      id === "block"
        ? !u.blocked
        : id === "unblock"
          ? u.blocked
          : id === "delete-unverified"
            ? !u.emailConfirmed
            : true,
    )

  async function signOut(reason?: string) {
    try {
      await logout()
      navigate("/login" + (reason ? "?reason=" + reason : ""), { replace: true })
    } catch (e) {
      setError(explain(e))
    }
  }

  async function execute({ id, past }: (typeof actions)[number]) {
    setBusy(true)
    try {
      const { affectedCount, signedOut } = await runCommand(
        id,
        selected.map((u) => u.id),
      )
      setChecked(new Set())
      if (signedOut) {
        await signOut(past)
        return
      }
      toast.add({
        title: affectedCount
          ? affectedCount + (affectedCount === 1 ? " user " : " users ") + past
          : "No changes. The selected accounts no longer match this action.",
        type: affectedCount ? "success" : "info",
      })
      await load()
    } catch (e) {
      setError(explain(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <header className="mast">
        <div className="wrap">
          <span className="task-name">Task 5</span>
          <div className="account">
            <span className="truncate" title={me?.email}>
              {me?.name}
            </span>
            <Button variant="outline" onClick={() => signOut()} disabled={busy}>
              <LogOut data-icon="inline-start" />
              Sign out
            </Button>
          </div>
        </div>
      </header>
      <main className="wrap directory">
        <div className="title-row">
          <h1>Users</h1>
          <Button variant="ghost" onClick={load} disabled={busy}>
            <RefreshCw data-icon="inline-start" />
            Refresh
          </Button>
        </div>
        <div className="toolbar">
          <div className="commands" role="group" aria-label="User actions">
            {actions.map((action) => (
              <Tooltip key={action.id}>
                <TooltipTrigger render={<span className="inline-flex" />}>
                  <Button
                    aria-label={action.title}
                    variant={action.id === "block" ? "default" : "outline"}
                    size={action.id === "block" ? "lg" : "icon-lg"}
                    disabled={busy || !canRun(action.id)}
                    onClick={() => execute(action)}
                  >
                    <action.Icon data-icon={action.id === "block" ? "inline-start" : undefined} />
                    {action.id === "block" && "Block"}
                  </Button>
                </TooltipTrigger>
                <TooltipContent>{action.title}</TooltipContent>
              </Tooltip>
            ))}
            <span className="count" aria-live="polite">
              {selected.length} selected
            </span>
          </div>
          <div className="search">
            <Search size={16} />
            <Input
              type="search"
              aria-label="Search users"
              placeholder="Search by name or email"
              value={filter}
              onChange={(e) => {
                setFilter(e.target.value)
                setChecked(new Set())
              }}
            />
          </div>
        </div>
        {error && <Notice>{error}</Notice>}
        <label className="mobile-sort">
          Sort by
          <select
            aria-label="Sort users"
            value={sort + (desc ? "-desc" : "-asc")}
            onChange={(event) => {
              const [field, direction] = event.target.value.split("-")
              setSort(field as Sort)
              setDesc(direction === "desc")
            }}
          >
            {Object.entries(columns).flatMap(([key, label]) => [
              <option key={key + "-asc"} value={key + "-asc"}>
                {label} ↑
              </option>,
              <option key={key + "-desc"} value={key + "-desc"}>
                {label} ↓
              </option>,
            ])}
          </select>
        </label>
        <Table aria-label="User directory">
          <TableHeader>
            <TableRow>
              <TableHead className="select">
                <Checkbox
                  aria-label="Select all visible users"
                  checked={all}
                  indeterminate={!all && selected.length > 0}
                  disabled={busy || !rows.length}
                  onCheckedChange={(v) => setChecked(new Set(v ? rows.map((u) => u.id) : []))}
                />
              </TableHead>
              {(Object.keys(columns) as Sort[]).map((key) => {
                const Icon = sort !== key ? ArrowUpDown : desc ? ArrowDown : ArrowUp
                return (
                  <TableHead
                    key={key}
                    className={key}
                    aria-sort={sort !== key ? "none" : desc ? "descending" : "ascending"}
                  >
                    <button
                      className="sort"
                      onClick={() => {
                        setSort(key)
                        setDesc(key === sort ? !desc : key === "lastLoginAt")
                      }}
                    >
                      {columns[key]} <Icon size={14} />
                    </button>
                  </TableHead>
                )
              })}
              <TableHead className="chart">
                Activity <span className="muted">1h (5min candle)</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {!rows.length && (
              <TableRow>
                <TableCell colSpan={6} className="empty">
                  {!data
                    ? error
                      ? "Couldn’t load users. Use Refresh to retry."
                      : "Loading users…"
                    : "No users match your search."}
                </TableCell>
              </TableRow>
            )}
            {rows.map((u) => (
              <TableRow key={u.id} data-state={checked.has(u.id) ? "selected" : undefined}>
                <TableCell className="select">
                  <Checkbox
                    checked={checked.has(u.id)}
                    aria-label={"Select " + u.email}
                    disabled={busy}
                    onCheckedChange={(v) =>
                      setChecked((prev) => {
                        const next = new Set(prev)
                        if (v) next.add(u.id)
                        else next.delete(u.id)
                        return next
                      })
                    }
                  />
                </TableCell>
                <TableCell className="name">
                  <strong>{u.name}</strong>
                  {u.id === data?.me && <span className="you">You</span>}
                  <div className="compact muted">{u.email}</div>
                </TableCell>
                <TableCell className="email">{u.email}</TableCell>
                <TableCell className="status">
                  <Badge variant={u.blocked ? "default" : u.emailConfirmed ? "secondary" : "outline"}>
                    {u.blocked ? <LockKeyhole /> : u.emailConfirmed ? <Check /> : <CircleDashed />}
                    {status(u)}
                  </Badge>
                  <div className="compact time">
                    <LastLogin value={u.lastLoginAt} />
                  </div>
                  <div className="compact bars">
                    <Activity values={u.activity} last={data!.lastBucket} />
                  </div>
                </TableCell>
                <TableCell className="lastLoginAt">
                  <LastLogin value={u.lastLoginAt} />
                </TableCell>
                <TableCell className="chart">
                  <Activity values={u.activity} last={data!.lastBucket} />
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
        {data && (
          <p className="foot">
            {query ? rows.length + " of " : ""}
            {data.users.length} {data.users.length === 1 ? "user" : "users"}

          </p>
        )}
      </main>
    </>
  )
}
