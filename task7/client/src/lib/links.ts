import { notify } from "@/lib/notifications"

export const boardUrl = (id: string) => location.origin + "/board/" + id

export async function copy(value: string) {
  try {
    await navigator.clipboard.writeText(value)
    notify("Link copied")
  } catch {
    window.prompt("Copy this link", value)
  }
}
