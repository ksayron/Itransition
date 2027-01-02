import { useState } from "react"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { NativeSelect, NativeSelectOption as Opt } from "@/components/ui/native-select"
import { Field, FieldSet, FieldLabel, FieldLegend } from "@/components/ui/field"
import { Modal } from "@/components/Modal"
import { failure } from "@/lib/notifications"
import { type Member, type Change } from "@/types"

export const roles: Record<number, string> = {
  0: "No access",
  1: "Viewer",
  3: "Editor",
  7: "Contributor",
  15: "Manager",
}

export function Role({ person, change }: { person: Member; change: Change }) {
  const [custom, set] = useState(false)
  const [mask, update] = useState(person.access || 1)

  const save = (access: number | null) =>
    change("role", { user: person.id, access })
      .then(() => set(false))
      .catch(failure)

  let selected = "default"
  if (person.access !== null) {
    selected = roles[person.access] ? String(person.access) : "custom"
  }

  return (
    <>
      <NativeSelect
        aria-label={"Role for " + person.name}
        value={selected}
        onChange={(e) => {
          if (e.target.value === "custom") {
            update(person.access || 1)
            set(true)
          } else void save(e.target.value === "default" ? null : Number(e.target.value))
        }}
      >
        <Opt value="default">Default</Opt>
        {[1, 3, 7, 15, 0].map((n) => (
          <Opt key={n} value={n}>
            {roles[n]}
          </Opt>
        ))}
        <Opt value="custom">Custom</Opt>
      </NativeSelect>
      {selected === "custom" && (
        <Button variant="link" onClick={() => set(true)}>
          Edit
        </Button>
      )}
      {custom && (
        <Modal title={"Permissions for " + person.name} close={() => set(false)}>
          <FieldSet>
            <FieldLegend>Board permissions</FieldLegend>
            {["View pages", "Edit existing pages", "Add and remove pages", "Manage permissions"].map(
              (text, i) => (
                <Field orientation="horizontal" key={text}>
                  <Checkbox
                    id={"flag" + i}
                    checked={!!(mask & (1 << i))}
                    onCheckedChange={(checked) => {
                      if (checked) {
                        update(mask | 1 | (1 << i))
                      } else if (i === 0) {
                        update(0)
                      } else {
                        update(mask & ~(1 << i))
                      }
                    }}
                  />
                  <FieldLabel htmlFor={"flag" + i}>{text}</FieldLabel>
                </Field>
              ),
            )}
          </FieldSet>
          <Button onClick={() => save(mask)}>Apply permissions</Button>
        </Modal>
      )}
    </>
  )
}
