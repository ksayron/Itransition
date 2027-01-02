import { useState } from "react"
import { KeyRound } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Modal } from "@/components/Modal"
import { boardUrl, copy } from "@/lib/links"
import { notify, failure } from "@/lib/notifications"
import { type PanelProps } from "./types"

export function Ownership({ board, change, close }: PanelProps) {
  const [link, set] = useState("")
  const active = board.expires && Date.parse(board.expires) > Date.now()
  return (
    <Modal title="Board ownership" close={close}>
      <p>
        Your ownership is saved in this browser. Keep a private recovery link to transfer ownership to another
        browser.
      </p>
      <p className="hint">
        Anyone with this link can take ownership of this board. It works once and expires in 30 days. Creating
        another link cancels the previous one.
      </p>
      {link && <Input readOnly value={link} aria-label="Recovery link" onFocus={(e) => e.target.select()} />}
      {link ? (
        <Button onClick={() => copy(link)}>Copy recovery link</Button>
      ) : (
        <Button
          onClick={async () => {
            try {
              const { token } = await change("recovery")
              set(boardUrl(board.id) + "#recover=" + token)
            } catch (e) {
              failure(e)
            }
          }}
        >
          <KeyRound />
          {active ? "Replace recovery link" : "Generate recovery link"}
        </Button>
      )}
      {active && (
        <div className="between">
          <small>Expires {new Date(board.expires!).toLocaleDateString()}</small>
          <Button
            variant="outline"
            onClick={() =>
              change("revoke")
                .then(() => {
                  set("")
                  notify("Recovery link revoked")
                })
                .catch(failure)
            }
          >
            Revoke link
          </Button>
        </div>
      )}
    </Modal>
  )
}
