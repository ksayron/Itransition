import { Button } from "@/components/ui/button"
import { DropdownMenu, DropdownMenuTrigger, DropdownMenuGroup, DropdownMenuItem, DropdownMenuContent } from "@/components/ui/dropdown-menu"
import { Ellipsis } from "lucide-react"

export function Options({
  items,
  label = "More options",
}: {
  items: Record<string, () => void>
  label?: string
}) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger render={<Button variant="ghost" size="icon" aria-label={label} />}>
        <Ellipsis />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuGroup>
          {Object.entries(items).map(([text, fn]) => (
            <DropdownMenuItem key={text} onClick={fn}>
              {text}
            </DropdownMenuItem>
          ))}
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
