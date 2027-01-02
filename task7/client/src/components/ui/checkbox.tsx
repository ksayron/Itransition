import { Checkbox as Primitive } from "@base-ui/react/checkbox"
import { CheckIcon } from "lucide-react"

export function Checkbox(props: Primitive.Root.Props) {
  return (
    <Primitive.Root
      className="grid size-4 place-items-center rounded-sm border border-input data-checked:bg-primary data-checked:text-primary-foreground"
      {...props}
    >
      <Primitive.Indicator>
        <CheckIcon size={14} />
      </Primitive.Indicator>
    </Primitive.Root>
  )
}
