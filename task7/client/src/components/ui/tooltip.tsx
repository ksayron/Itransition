import { Tooltip as Primitive } from "@base-ui/react/tooltip"

export const TooltipProvider = Primitive.Provider
export const Tooltip = Primitive.Root
export const TooltipTrigger = Primitive.Trigger

export function TooltipContent({
  side,
  children,
}: React.PropsWithChildren<Pick<Primitive.Positioner.Props, "side">>) {
  return (
    <Primitive.Portal>
      <Primitive.Positioner side={side} sideOffset={4}>
        <Primitive.Popup className="max-w-xs rounded-md bg-foreground px-3 py-1.5 text-xs text-background">
          {children}
        </Primitive.Popup>
      </Primitive.Positioner>
    </Primitive.Portal>
  )
}
