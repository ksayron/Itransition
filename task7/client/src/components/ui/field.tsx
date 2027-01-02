import { cn } from "@/lib/utils"
export { Label as FieldLabel } from "./label"

export function FieldSet({ children }: React.PropsWithChildren) {
  return <fieldset className="grid gap-3">{children}</fieldset>
}

export function FieldLegend({ children }: React.PropsWithChildren) {
  return <legend className="mb-3 font-medium">{children}</legend>
}

export function FieldGroup({ children }: React.PropsWithChildren) {
  return <div className="flex flex-col gap-4">{children}</div>
}

export function Field({
  orientation = "vertical",
  children,
}: React.PropsWithChildren<{ orientation?: "vertical" | "horizontal" }>) {
  return (
    <div
      role="group"
      className={cn("flex gap-2", orientation === "horizontal" ? "items-center" : "flex-col")}
    >
      {children}
    </div>
  )
}
