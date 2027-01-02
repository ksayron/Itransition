import { type User } from "@/types"

export type WorkspaceProps = { me: User; id: string; profile: () => void }
