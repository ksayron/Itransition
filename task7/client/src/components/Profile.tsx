import { useState } from "react"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field"
import { Check } from "lucide-react"
import { type User } from "@/types"
import { api } from "@/api/client"
import { failure } from "@/lib/notifications"
import { Modal } from "@/components/Modal"

const colors = ["#52525b", "#b93851", "#b45309", "#147760", "#2077ac", "#4f56b5", "#8947af", "#be367d"]
export function Profile({ me, save, close }: { me?: User; save: (u: User) => void; close: () => void }) {
  const [name, set] = useState(me?.name ?? "")
  const [color, paint] = useState(() => me?.color ?? colors[Math.floor(Math.random() * colors.length)])
  const [busy, wait] = useState(false)
  return (
    <Modal title={me ? "Guest profile" : "What’s your name?"} close={close}>
      <form
        onSubmit={async (e) => {
          e.preventDefault()
          wait(true)
          try {
            save(await api<User>("me", { name, color }))
          } catch (err) {
            failure(err)
            wait(false)
          }
        }}
      >
        <FieldGroup>
          <p className="hint">
            Others will see this name and cursor color. Your profile stays in this browser.
          </p>
          <Field>
            <FieldLabel htmlFor="nickname">Nickname</FieldLabel>
            <Input
              autoFocus id="nickname"
              autoComplete="nickname"
              required
              maxLength={32}
              placeholder="Your name"
              value={name}
              onChange={(e) => set(e.target.value)}
            />
          </Field>
          <div className="between">
            {colors.map((c, i) => (
              <button
                key={c}
                className="swatch"
                style={{ backgroundColor: c }}
                type="button"
                aria-label={"Color " + (i + 1)}
                aria-pressed={color === c}
                onClick={() => paint(c)}
              >
                {color === c && <Check size={15} />}
              </button>
            ))}
          </div>
          <Button type="submit" disabled={!name.trim() || busy}>
            {me ? "Save changes" : "Continue"}
          </Button>
        </FieldGroup>
      </form>
    </Modal>
  )
}
