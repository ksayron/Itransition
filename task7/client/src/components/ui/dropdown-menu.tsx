import { Menu } from "@base-ui/react/menu"

export const DropdownMenu = Menu.Root
export const DropdownMenuTrigger = Menu.Trigger
export const DropdownMenuGroup = Menu.Group

export function DropdownMenuContent({
  align,
  children,
}: React.PropsWithChildren<Pick<Menu.Positioner.Props, "align">>) {
  return (
    <Menu.Portal>
      <Menu.Positioner align={align} sideOffset={4}>
        <Menu.Popup className="max-h-(--available-height) min-w-36 overflow-auto rounded-md border bg-background p-1 shadow-sm">
          {children}
        </Menu.Popup>
      </Menu.Positioner>
    </Menu.Portal>
  )
}

export function DropdownMenuItem(props: Menu.Item.Props) {
  return (
    <Menu.Item
      className="cursor-pointer rounded-sm px-2 py-1.5 outline-none data-highlighted:bg-muted"
      {...props}
    />
  )
}
