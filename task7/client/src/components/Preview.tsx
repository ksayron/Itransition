import { type Page } from "@/types"

export function Preview({ page }: { page: Pick<Page, "id" | "preview"> }) {
  return (
    <div className="preview">
      {page.preview && (
        <img
          loading="lazy"
          src={"/api/preview/" + page.id + "?v=" + encodeURIComponent(page.preview)}
          alt=""
        />
      )}
    </div>
  )
}
