import { cva, type VariantProps } from "class-variance-authority"

const badge = cva("rounded-md px-2 py-0.5 text-xs whitespace-nowrap", {
  variants: {
    variant: {
      default: "bg-primary text-primary-foreground",
      secondary: "bg-muted",
      outline: "border",
    },
  },
  defaultVariants: { variant: "default" },
})

export function Badge({ variant, children }: React.PropsWithChildren<VariantProps<typeof badge>>) {
  return <span className={badge({ variant })}>{children}</span>
}
