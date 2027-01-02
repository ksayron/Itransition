import { Toast } from "@base-ui/react/toast"
import { XIcon } from "lucide-react"
import { Button } from "./button"

export const toast = Toast.createToastManager()

function ToastList() {
  const { toasts } = Toast.useToastManager()
  return toasts.map((item) => (
    <Toast.Root
      key={item.id}
      toast={item}
      className="between rounded-md border bg-background py-1 pr-1 pl-3 shadow-sm"
    >
      <Toast.Title className="text-sm font-medium wrap-anywhere" />
      <Toast.Close aria-label="Close toast" render={<Button variant="ghost" size="icon" />}>
        <XIcon />
      </Toast.Close>
    </Toast.Root>
  ))
}

export function Toaster() {
  return (
    <Toast.Provider toastManager={toast}>
      <Toast.Portal>
        <Toast.Viewport className="fixed right-4 bottom-4 left-4 grid gap-2 sm:left-auto sm:w-88">
          <ToastList />
        </Toast.Viewport>
      </Toast.Portal>
    </Toast.Provider>
  )
}
