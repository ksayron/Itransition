import { useEffect, useRef, useState } from "react"
import { api } from "@/api/client"

export function useRefresh<T>(url: string, delay = 3000) {
  const [data, set] = useState<T>()
  const [error, fail] = useState("")
  const seq = useRef(0)

  async function refresh() {
    const n = ++seq.current
    try {
      const value = await api<T>(url)
      if (n === seq.current) {
        set(value)
        fail("")
      }
    } catch (e) {
      if (n === seq.current) fail((e as Error).message)
    }
  }

  useEffect(() => {
    void refresh()
    const t = setInterval(refresh, delay)
    return () => {
      clearInterval(t)
      seq.current++
    }
  }, [url])

  return { data, refresh, error }
}
