import * as Y from "yjs"
import { type WebsocketProvider, messageSync } from "y-websocket"
import { messageYjsUpdate } from "y-protocols/sync"
import { peekVarUint, readVarUint, readVarUint8Array } from "lib0/decoding"
import type { ExcalidrawImperativeAPI as Editor } from "@excalidraw/excalidraw/types"

export function attachGesture(
  editor: Editor, provider: WebsocketProvider, doc: Y.Doc,
  history: Y.UndoManager, flush: () => void, isDisposed: () => boolean,
) {
  let drawing = false
  const incoming: Uint8Array[] = []
  const sync = provider.messageHandlers[messageSync]
  provider.messageHandlers[messageSync] = (...args) => {
    const decoder = args[1]
    if (!drawing || peekVarUint(decoder) !== messageYjsUpdate) return sync(...args)
    readVarUint(decoder)
    incoming.push(readVarUint8Array(decoder))
  }

  const finish = () => {
    drawing = false
    if (incoming.length) Y.applyUpdate(doc, Y.mergeUpdates(incoming.splice(0)), provider)
  }

  const start = editor.onPointerDown(() => {
    flush()
    history.stopCapturing()
    history.captureTimeout = Infinity
    drawing = true
  })

  const endGesture = () => {
    if (isDisposed() || !drawing) return
    history.captureTimeout = 650
    history.stopCapturing()
    flush()
    finish()
  }

  const end = editor.onPointerUp(() => requestAnimationFrame(endGesture))
  window.addEventListener("blur", endGesture)
  window.addEventListener("pointercancel", endGesture)
  window.addEventListener("pagehide", flush)

  function onKeyDown(event: KeyboardEvent) {
    if (event.key !== "Delete" && event.key !== "Backspace") return
    const target = event.target
    if (!(target instanceof HTMLElement) || !target.closest(".canvas .excalidraw")) return
    if (target.closest("input, textarea, [contenteditable=true]")) return

    history.stopCapturing()
    flush()
  }

  window.addEventListener("keydown", onKeyDown, true)

  return { finish, start, end, endGesture, onKeyDown }
}
