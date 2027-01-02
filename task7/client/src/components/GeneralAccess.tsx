import { Field, FieldLabel } from "@/components/ui/field"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"

export const defaults: Record<number, string> = {
  0: "Restricted",
  1: "Anyone can view",
  3: "Anyone can edit",
  7: "Anyone can edit and manage pages",
}
export function General({ value, change }: { value: number; change: (n: number) => void }) {
  return (
    <Field>
      <FieldLabel htmlFor="access">General access</FieldLabel>
      <NativeSelect id="access" value={value} onChange={(e) => change(+e.target.value)}>
        {[3, 1, 7, 0].map((n) => (
          <NativeSelectOption key={n} value={n}>
            {defaults[n]}
          </NativeSelectOption>
        ))}
      </NativeSelect>
      {value === 0 && (
        <p className="hint">Only approved guests can open this board. Others can request access by link.</p>
      )}
    </Field>
  )
}
