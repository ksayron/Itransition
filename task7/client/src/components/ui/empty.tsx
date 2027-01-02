export function Empty({ children }: React.PropsWithChildren) {
  return <div className="grid justify-items-center gap-3 py-12 text-center">{children}</div>
}

export function EmptyTitle({ children }: React.PropsWithChildren) {
  return <p className="text-muted-foreground">{children}</p>
}
