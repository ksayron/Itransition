import { Dialog as Primitive } from "@base-ui/react/dialog"
import { XIcon } from "lucide-react"
import { Button } from "./button"
import { cn } from "@/lib/utils"

export const Dialog = Primitive.Root

export function DialogContent({ className, children, ...props }: Primitive.Popup.Props) {
  return (
    <Primitive.Portal>
      <Primitive.Backdrop className="fixed inset-0 bg-black/20" />
      <Primitive.Popup className={cn("dialog max-w-sm", className)} {...props}>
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

export function DialogTitle(props: Primitive.Title.Props) {
  return <Primitive.Title className="pr-8 text-base font-semibold" {...props} />
}

export function DialogFooter({ children }: React.PropsWithChildren) {
  return <div className="flex justify-end gap-2">{children}</div>
}
