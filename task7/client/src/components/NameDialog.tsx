import { useState } from "react"
import { Button } from "@/components/ui/button"
import { DialogFooter } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field"
import { General } from "@/components/GeneralAccess"
import { Modal } from "@/components/Modal"
import { failure } from "@/lib/notifications"

export function NameDialog({
  title,
  initial = "",
  label = "Board name",
  create = false,
  submit,
  close,
  ok = "Save",
}: {
  title: string
  initial?: string
  label?: string
  create?: boolean
  submit: (name: string, access: number) => Promise<unknown>
  close: () => void
  ok?: string
}) {
  const [value, set] = useState(initial)
  const [access, change] = useState(3)
  const [busy, wait] = useState(false)

  return (
    <Modal title={title} close={close}>
      <form
        onSubmit={async (e) => {
          e.preventDefault()
          wait(true)
          try {
            await submit(value.trim(), access)
            close()
          } catch (err) {
            failure(err)
            wait(false)
          }
        }}
      >
        <FieldGroup>
          <Field>
            <FieldLabel htmlFor="name">{label}</FieldLabel>
            <Input
              autoFocus
              id="name"
              maxLength={80}
              placeholder={create ? "Untitled board" : label}
              value={value}
              onChange={(e) => set(e.target.value)}
            />
          </Field>
          {create && <General value={access} change={change} />}
          <DialogFooter>
            <Button variant="outline" type="button" onClick={close}>
              Cancel
            </Button>
            <Button disabled={busy || (!create && !value.trim())} type="submit">
              {ok}
            </Button>
          </DialogFooter>
        </FieldGroup>
      </form>
    </Modal>
  )
}
