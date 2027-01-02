export async function api<T>(url: string, data?: object): Promise<T> {
  const r = await fetch(
    "/api/" + url, data
      ? {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify(data),
          keepalive: url.endsWith("/activity"),
        } : {},
  )

  if (!r.ok) {
    const message = await r.json().catch(() => null)
    if (typeof message === "string") throw new Error(message)
    if (r.status === 403) throw new Error("You don't have permission.")
    if (r.status === 404) throw new Error("Board not found.")
    throw new Error("Request failed. Please try again.")
  }

  return r.json()
}
