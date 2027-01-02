import { useState } from "react"
import { Plus } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Sheet, SheetTitle, SheetContent, SheetHeader } from "@/components/ui/sheet"
import { Face } from "@/components/Face"
import { Preview } from "@/components/Preview"
import { Options } from "@/components/Options"
import { NameDialog } from "@/components/NameDialog"
import { Modal } from "@/components/Modal"
import { failure } from "@/lib/notifications"
import { type Page } from "@/types"
import { type PanelProps } from "./types"

export function Pages({
  board,
  change,
  close,
  current,
  go,
}: PanelProps & { current: string; go: (id: string) => void }) {
  const [rename, title] = useState<Page>()
  const [deleting, remove] = useState<Page>()

  const can = !!(board.rights & 4)
  return (
    <Sheet
      open
      onOpenChange={(v) => {
        if (!v) close()
      }}
    >
      <SheetContent side="left">
        <SheetHeader>
          <SheetTitle>Pages · {board.pages.length}</SheetTitle>
        </SheetHeader>
        <div className="panel-scroll">
          {board.pages.map((p, i) => (
            <div className="page-item" key={p.id}>
              <button
                className="page-tab"
                aria-label={"Open " + p.name}
                aria-current={p.id === current}
                onClick={() => go(p.id)}
              >
                <Preview page={p} />
              </button>
              <div className="between">
                <span className="truncate">
                  {i + 1}. {p.name}
                </span>
                <div className="cluster">
                  <div className="avatars">
                    {board.people
                      .filter((u) => p.online.includes(u.id))
                      .map((u) => (
                        <span key={u.id} title={u.name}>
                          <Face user={u} />
                        </span>
                      ))}
                  </div>
                  {can && (
                    <Options
                      label={"Options for " + p.name}
                      items={{
                        Rename: () => title(p),
                        ...(board.pages.length > 1 ? { "Delete page": () => remove(p) } : {}),
                      }}
                    />
                  )}
                </div>
              </div>
            </div>
          ))}
        </div>
        {can && (
          <div className="p-4 pt-0">
            <Button
              className="w-full"
              onClick={() =>
                change("add")
                  .then((r) => go(r.id))
                  .catch(failure)
              }
            >
              <Plus />
              Add page
            </Button>
          </div>
        )}
        {rename && (
          <NameDialog
            title="Rename page"
            label="Page name"
            initial={rename.name}
            submit={(name) => change("title", { name, page: rename.id })}
            close={() => title(undefined)}
          />
        )}
        {deleting && (
          <Modal title="Delete page?" close={() => remove(undefined)}>
            <p>Everyone will lose access to “{deleting.name}” and its drawings. This cannot be undone.</p>
            <Button
              onClick={() =>
                change("remove", { page: deleting.id })
                  .then(() => remove(undefined))
                  .catch(failure)
              }
            >
              Confirm deletion
            </Button>
          </Modal>
        )}
      </SheetContent>
    </Sheet>
  )
}
