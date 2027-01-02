import { Dialog as Primitive } from "@base-ui/react/dialog"
import { XIcon } from "lucide-react"
import { Button } from "./button"
import { cn } from "@/lib/utils"

export const Sheet = Primitive.Root

export function SheetContent({
  side = "right",
  children,
}: React.PropsWithChildren<{ side?: "left" | "right" }>) {
  return (
    <Primitive.Portal>
      <Primitive.Backdrop className="fixed inset-0 bg-black/20" />
      <Primitive.Popup
        className={cn(
          "fixed inset-y-0 flex w-11/12 max-w-sm flex-col gap-4 bg-background",
          side === "left" ? "left-0" : "right-0",
        )}
      >
        {children}
        <Primitive.Close
          aria-label="Close"
          render={<Button className="absolute top-3 right-3" variant="ghost" size="icon" />}
        >
          <XIcon />
        </Primitive.Close>
      </Primitive.Popup>
    </Primitive.Portal>
  )
}

export function SheetHeader({ children }: React.PropsWithChildren) {
  return <div className="px-4 pt-4">{children}</div>
}

export function SheetTitle(props: Primitive.Title.Props) {
  return <Primitive.Title className="text-base font-semibold" {...props} />
}
