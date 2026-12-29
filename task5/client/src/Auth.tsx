import { useEffect, useState, type FormEvent, type ReactNode } from "react"
import { Link, useLocation, useNavigate, useSearchParams } from "react-router-dom"
import { ArrowLeft, CircleAlert, CircleCheck, Eye, EyeOff } from "lucide-react"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field"
import { auth, explain, login, loginNotice } from "./api"

const modes = {
  login: ["Sign in", "", "Sign in"],
  register: ["Create account", "", "Create account"],
  "forgot-password": [
    "Forgot password?",
    "Enter your email to request a password reset link.",
    "Send reset link",
  ],
  "reset-password": ["Reset password", "Choose a new password for your account.", "Save new password"],
}

export function Notice({ children, success = false }: { children: ReactNode; success?: boolean }) {
  return (
    <Alert>
      {success ? <CircleCheck /> : <CircleAlert />}
      <AlertDescription>{children}</AlertDescription>
    </Alert>
  )
}

function FormShell({
  title,
  description,
  children,
}: {
  title: string
  description?: string
  children: ReactNode
}) {
  useEffect(() => {
    document.title = title + " · Task 5"
  }, [title])
  return (
    <main className="auth">
      <div className="form-wrap">
        <p className="task-name">Task 5</p>
        <h1>{title}</h1>
        {description && <p className="intro">{description}</p>}
        {children}
      </div>
    </main>
  )
}

function Password({ field, label, existing = false }: { field: string; label: string; existing?: boolean }) {
  const [visible, show] = useState(false)
  return (
    <Field>
      <div className="field-top">
        <FieldLabel htmlFor={field}>{label}</FieldLabel>
        {existing && <Link to="/forgot-password">Forgot password?</Link>}
      </div>
      <div className="secret">
        <Input
          id={field}
          name={field}
          required
          type={visible ? "text" : "password"}
          autoComplete={existing ? "current-password" : "new-password"}
        />
        <Button
          type="button"
          size="icon"
          variant="ghost"
          aria-label={(visible ? "Hide " : "Show ") + label.toLowerCase()}
          onClick={() => show(!visible)}
        >
          {visible ? <EyeOff /> : <Eye />}
        </Button>
      </div>
    </Field>
  )
}

function linkData(params: URLSearchParams) {
  return { userId: params.get("userId"), code: params.get("code") }
}

export function AuthPage({ mode }: { mode: keyof typeof modes }) {
  const [params] = useSearchParams()
  const location = useLocation()
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [sent, setSent] = useState(false)
  const [title, description, submit] = modes[mode]
  const isLogin = mode === "login"
  const reset = mode === "reset-password"
  const forgot = mode === "forgot-password"
  const notice = loginNotice(params.get("reason")) ?? location.state?.message
  const success = location.state?.success
  const link = linkData(params)
  const missing = reset && (!link.userId || !link.code)

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const value = (key: string) => String(data.get(key) ?? "")
    const email = value("email").trim()
    const password = value("password")
    if (reset && password !== value("repeat")) return setError("The passwords don't match.")
    if (mode === "register" && !value("name").trim()) return setError("Enter your name.")
    setError(undefined)
    setBusy(true)
    try {
      if (isLogin) {
        await login(email, password)
        navigate("/users", { replace: true })
      } else if (forgot) {
        await auth.post("/forgot-password", { email })
        setSent(true)
      } else {
        await auth.post(
          "/" + mode,
          reset ? { ...link, password } : { name: value("name").trim(), email, password },
        )
        navigate("/login", {
          replace: true,
          state: {
            success: true,
            message: reset
              ? "Password updated. Sign in with your new password."
              : "Account created. Check your email to confirm your address. You can sign in now.",
          },
        })
      }
    } catch (e) {
      setError(explain(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <FormShell
      title={sent ? "Check your email" : title}
      description={sent || missing ? undefined : description}
    >
      {sent ? (
        <Notice success>
          If the address belongs to a verified account, we'll send a password reset link.
        </Notice>
      ) : missing ? (
        <Notice>Open the link from your email to reset your password.</Notice>
      ) : (
        <form onSubmit={save}>
          <FieldGroup>
            {(error || notice) && <Notice success={!error && success}>{error || notice}</Notice>}
            {mode === "register" && (
              <Field>
                <FieldLabel htmlFor="name">Name</FieldLabel>
                <Input name="name" id="name" autoComplete="name" required maxLength={100} />
              </Field>
            )}
            {!reset && (
              <Field>
                <FieldLabel htmlFor="email">Email</FieldLabel>
                <Input
                  name="email"
                  id="email"
                  type="email"
                  autoComplete="email"
                  placeholder="you@example.com"
                  required
                  maxLength={256}
                />
              </Field>
            )}
            {!forgot && (
              <Password field="password" label={reset ? "New password" : "Password"} existing={isLogin} />
            )}
            {reset && <Password field="repeat" label="Confirm password" />}
            <Button type="submit" size="lg" disabled={busy}>
              {busy ? "Please wait…" : submit}
            </Button>
          </FieldGroup>
        </form>
      )}
      <div className="switch">
        {isLogin ? (
          <>
            Don't have an account? <Link to="/register">Create account</Link>
          </>
        ) : reset && (error || missing) ? (
          <Link to="/forgot-password">Request another link</Link>
        ) : (
          <Link to="/login">
            <ArrowLeft size={15} /> Back to sign in
          </Link>
        )}
      </div>
    </FormShell>
  )
}

export function ConfirmPage() {
  const [params] = useSearchParams()
  const [result, setResult] = useState<{ message: string; ok: boolean }>()
  useEffect(() => {
    const link = linkData(params)
    if (!link.userId || !link.code) {
      setResult({ ok: false, message: "Open the link from your confirmation email." })
      return
    }
    auth
      .post("/confirm-email", link)
      .then(() => setResult({ ok: true, message: "Your email has been confirmed." }))
      .catch((e) => setResult({ ok: false, message: explain(e) }))
  }, [params])
  return (
    <FormShell title="Email confirmation">
      {result ? <Notice success={result.ok}>{result.message}</Notice> : <p>Checking your link…</p>}
      <div className="switch">
        <Link to="/login">Back to sign in</Link>
      </div>
    </FormShell>
  )
}
