import { Avatar, AvatarFallback } from "@/components/ui/avatar"
import { type User } from "@/types"

export function Face({ user }: { user: User }) {
  return (
    <Avatar>
      <AvatarFallback style={{ background: user.color }}>
        {Array.from(user.name)[0]?.toUpperCase()}
      </AvatarFallback>
    </Avatar>
  )
}
