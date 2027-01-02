import * as Y from "yjs"
import { WebsocketProvider } from "y-websocket"
import { ExcalidrawBinding } from "@timephy/y-excalidraw"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"
import { api } from "@/api/client"
import { failure } from "@/lib/notifications"
import { type User } from "@/types"
import { type Edit, type Item, type Status } from "./types"
import { type PersonalHistory } from "./personalHistory"
import { attachGesture } from "./gesture"
import { createEditorAdapter } from "./editorAdapter"
import { jpeg } from "./jpeg"

export function connectDrawing(
  doc: Y.Doc, personal: PersonalHistory, editor: Editor,
  board: string, page: string, user: User, editable: boolean,
  report: (s: Status) => void,
) {
  const shapes = doc.getArray<Y.Map<unknown>>("elements")
  const { history, meta } = personal

  const base = "boards/" + board + "/"
  const provider = new WebsocketProvider(location.origin.replace(/^http/, "ws") + "/sync", page, doc, {
    disableBc: true,
  })
  provider.awareness.setLocalStateField("user", {
    id: user.id,
    name: user.name,
    color: { stroke: user.color, background: user.color + "33" },
  })
  let binding: ExcalidrawBinding | undefined
  let disposed = false
  let pending: Item | undefined
  let state = "Connecting"
  let previewTimer = 0
  let activityTimer = 0

  const refresh = () =>
    report({
      connection: state,
      undo: meta(history.undoStack.at(-1))?.title,
      redo: meta(history.redoStack.at(-1))?.title,
    })

  const log = (action: Edit, mode = "") =>
    api(base + "activity", { page, name: mode + action.title, element: action.ids[0] }).catch(failure)

  const flush = () => {
    clearTimeout(activityTimer)
    if (pending) {
      const a = meta(pending)
      if (a) void log(a)
      pending = undefined
    }
  }

  let dirty = false

  async function preview() {
    clearTimeout(previewTimer)
    if (!dirty) return
    dirty = false
    try {
      const data = await jpeg(editor, true)
      await api(base + "preview", { page, image: data.split(",")[1] })
    } catch {
      if (!disposed) failure(new Error("Preview could not be updated."))
    }
  }

  const local = ({ stackItem }: { stackItem: Item }) => {
    if (!personal.state.reversing) {
      if (pending !== stackItem) flush()
      pending = stackItem
      clearTimeout(activityTimer)
      activityTimer = window.setTimeout(flush, 680)
    }

    dirty = true
    clearTimeout(previewTimer)
    previewTimer = window.setTimeout(preview, 750)
    refresh()
  }

  history.on("stack-item-added", local)
  history.on("stack-item-updated", local)

  const run = (mode: "undo" | "redo") => {
    if (!editable || !binding || disposed) return
    flush()
    const action = meta((mode === "undo" ? history.undoStack : history.redoStack).at(-1))
    if (!action) return

    personal.state.reversing = action
    try {
      if (history[mode]()) void log(action, mode === "undo" ? "Undo · " : "Redo · ")
    } finally {
      personal.state.reversing = undefined
      history.stopCapturing()
      refresh()
    }
  }

  for (const mode of ["undo", "redo"] as const)
    editor.registerAction({
      name: mode,
      label: "buttons." + mode,
      trackEvent: false,
      keyTest: (e) =>
        (e.ctrlKey || e.metaKey) &&
        ((e.code === "KeyZ" && e.shiftKey === (mode === "redo")) || (e.code === "KeyY" && mode === "redo")),
      perform: () => {
        run(mode)
        return false
      },
    })
  const { finish, start, end, endGesture, onKeyDown } =
    attachGesture(editor, provider, doc, history, flush, () => disposed)

  const synced = (ready: boolean) => {
    if (disposed || !ready) return
    if (!binding) {
      const adapter = createEditorAdapter(editor, doc, () => binding)

      binding = new ExcalidrawBinding(shapes, doc.getMap("files"), adapter, provider.awareness)
      if (editable) history.addTrackedOrigin(binding)
      const scene = editor.getSceneElements()
      if (scene.length) editor.scrollToContent(scene, { fitToViewport: true, viewportZoomFactor: 0.8 })
    }

    state = "Connected"
    refresh()
    requestAnimationFrame(() => {
      if (!disposed && !document.querySelector("[role=dialog]"))
        document.querySelector<HTMLElement>(".canvas .excalidraw")?.focus()
    })
  }

  provider.on("sync", synced)
  provider.on("status", ({ status }: { status: string }) => {
    if (!disposed && status !== "connected") {
      state = "Reconnecting"
      refresh()
    }
  })

  const changed = () => {
    if (!disposed) refresh()
  }
  doc.on("afterTransaction", changed)
  refresh()
  if (provider.synced) synced(true)

  return {
    run,
    locate(id: string) {
      const shape = editor.getSceneElements().find((s) => s.id === id)
      if (shape) editor.scrollToContent(shape, { animate: true })
      else failure(new Error("This element is no longer on the page."))
    },
    follow(id: string) {
      const peer = [...provider.awareness.getStates().values()].find((s) => s.user?.id === id)
      if (!peer?.pointer) return failure(new Error("Waiting for this guest to move their cursor."))
      const { width, height, zoom } = editor.getAppState()
      editor.updateScene({
        appState: {
          scrollX: width / (2 * zoom.value) - peer.pointer.x,
          scrollY: height / (2 * zoom.value) - peer.pointer.y,
        },
      })
    },
    pointer: (payload: Parameters<ExcalidrawBinding["onPointerUpdate"]>[0]) =>
      binding?.onPointerUpdate(payload),
    async download(name: string) {
      try {
        const a = document.createElement("a")
        a.download = name + ".jpg"
        a.href = await jpeg(editor, false)
        a.click()
      } catch (e) {
        failure(e)
      }
    },
    close() {
      disposed = true
      flush()
      void preview()
      history.captureTimeout = 650

      window.removeEventListener("pagehide", flush)
      window.removeEventListener("blur", endGesture)
      window.removeEventListener("pointercancel", endGesture)
      window.removeEventListener("keydown", onKeyDown, true)

      history.off("stack-item-added", local)
      history.off("stack-item-updated", local)
      history.stopCapturing()
      doc.off("afterTransaction", changed)

      start()
      end()
      if (binding) {
        history.removeTrackedOrigin(binding)
        binding.destroy()
      }
      provider.destroy()
      finish()
    },
  }
}
