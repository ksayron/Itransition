import { Avatar as Primitive } from "@base-ui/react/avatar"

export function Avatar(props: Primitive.Root.Props) {
  return <Primitive.Root className="flex size-7 shrink-0 overflow-hidden rounded-full" {...props} />
}

export function AvatarFallback(props: Primitive.Fallback.Props) {
  return <Primitive.Fallback className="grid size-full place-items-center text-xs text-white" {...props} />
}
