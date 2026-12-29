import { createRoot } from "react-dom/client"
import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom"
import { Toaster } from "@/components/ui/toast"
import { TooltipProvider } from "@/components/ui/tooltip"
import { AuthPage, ConfirmPage } from "./Auth"
import { lazy, Suspense } from "react"
import "./index.css"

const Users = lazy(() => import("./Users"))

createRoot(document.getElementById("root")!).render(
  <BrowserRouter>
    <TooltipProvider delay={250}>
      <Toaster>
        <Routes>
          <Route path="/" element={<Navigate to="/login" replace />} />
          {(["login", "register", "forgot-password", "reset-password"] as const).map((mode) => (
            <Route key={mode} path={"/" + mode} element={<AuthPage key={mode} mode={mode} />} />
          ))}
          <Route path="/confirm-email" element={<ConfirmPage />} />
          <Route
            path="/users"
            element={
              <Suspense fallback={<main className="auth">Loading users…</main>}>
                <Users />
              </Suspense>
            }
          />
          <Route
            path="*"
            element={
              <Navigate
                to="/login"
                replace
                state={{ message: "Page not found. Sign in to view users." }}
              />
            }
          />
        </Routes>
      </Toaster>
    </TooltipProvider>
  </BrowserRouter>,
)
