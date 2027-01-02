import { toast } from "@/components/ui/toast"

export const notify = (title: string) => toast.add({ title, timeout: 3500 })

export function failure(e: unknown) {
  notify(e instanceof Error ? e.message : "Something went wrong.")
}
