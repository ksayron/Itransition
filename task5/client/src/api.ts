import axios from "axios"

export type User = {
  id: string
  name: string
  email: string
  blocked: boolean
  emailConfirmed: boolean
  lastLoginAt: string | null
  activity: number[]
}
export type Directory = { users: User[]; lastBucket: string }
export type Command = "block" | "unblock" | "delete" | "delete-unverified"
type Session = { accessToken: string; userId: string }
export const auth = axios.create({ baseURL: "/api/auth", headers: { "X-Directory": "1" } })
const api = axios.create({ baseURL: "/api/users" })
let session: Session | undefined
let pending: Promise<Session> | undefined

const messages: Record<string, string> = {
  blocked: "Your account is blocked. You can sign in again once it is unblocked.",
  deleted: "Your account has been deleted. You can create a new account.",
  expired: "Your session has ended. Sign in to continue.",
  credentials: "Incorrect email or password. Check your details and try again.",
  duplicate: "This email is already registered. Sign in or reset your password.",
  invalidLink: "This link is invalid or has expired. Please check your latest email.",
  invalid: "Check your name, email and password and try again.",
}

export function explain(error: unknown) {
  if (axios.isAxiosError(error)) {
    if (!error.response) return "Couldn't connect to the server. Check your connection and retry."
    if (error.response.status === 429) return "Too many requests. Try again in a minute."
    const data = error.response.data
    if (messages[data?.error]) return messages[data.error]
    if (data?.errors) return Object.values(data.errors).flat().join(" ")
  }
  return "We couldn't complete this request. Please try again."
}

export async function login(email: string, password: string) {
  session = (await auth.post<Session>("/login", { email, password })).data
}

export async function logout() {
  await auth.post("/logout")
  session = undefined
}

function renew() {
  return (pending ??= auth
    .post<Session>("/refresh")
    .then((response) => (session = response.data))
    .finally(() => {
      pending = undefined
    }))
}

api.interceptors.request.use(async (config) => {
  const active = session ?? (await renew())
  config.headers.Authorization = "Bearer " + active.accessToken
  return config
})

api.interceptors.response.use(undefined, async (error) => {
  const status = error.response?.status
  if (status !== 401 && status !== 403) throw error
  const config = error.config
  if (status === 401 && config?.baseURL === "/api/users" && !config.retried) {
    const previous = session?.userId
    try {
      const next = await renew()
      if (previous === next.userId) return api.request({ ...config, retried: true })
    } catch (failure) {
      if (!axios.isAxiosError(failure) || ![401, 403].includes(failure.response?.status ?? 0)) throw failure
      error = failure
    }
  }
  session = undefined
  const reason = error.response?.data?.error || "expired"
  window.location.replace("/login?reason=" + encodeURIComponent(reason))
  throw error
})

export async function getDirectory() {
  const response = await api.get<Directory>("")
  return { ...response.data, me: session!.userId }
}

export async function runCommand(command: Command, ids: string[]) {
  const response = await api.post<{ affectedCount: number; signedOut: boolean }>("/" + command, { ids })
  return response.data
}

export function loginNotice(reason: string | null) {
  return reason ? messages[reason] : undefined
}
