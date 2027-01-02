export type Selection = {
  opened: string | null; toggle: (id: string) => void
  playing: string | null; setPlaying: (id: string | null) => void
}
