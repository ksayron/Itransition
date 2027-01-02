import { Tabs as Primitive } from "@base-ui/react/tabs"

export const Tabs = Primitive.Root

export function TabsList(props: Primitive.List.Props) {
  return <Primitive.List className="flex gap-5" {...props} />
}

export function TabsTrigger(props: Primitive.Tab.Props) {
  return (
    <Primitive.Tab
      className="h-8 border-b-2 border-transparent text-muted-foreground hover:text-foreground data-active:border-foreground data-active:text-foreground"
      {...props}
    />
  )
}
