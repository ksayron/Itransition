import { Bar, BarChart } from "recharts"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"

export default function Activity({ values, last }: { values: number[]; last: string }) {
  const total = values.reduce((n, count) => n + count, 0)
  if (!total)
    return (
      <span aria-label="No activity in the last hour" className="muted">
        —
      </span>
    )

  const summary = total + (total === 1 ? " action" : " actions") + " in the last hour"
  const data = values.map((count, i) => {
    const date = new Date(Date.parse(last) - (values.length - i - 1) * 300000)
    return { count, start: date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" }) }
  })

  return (
    <Tooltip>
      <TooltipTrigger render={<div tabIndex={0} className="activity" aria-label={summary} />}>
        <BarChart
          width={104}
          height={26}
          data={data}
          margin={{ top: 1, left: 0, bottom: 0, right: 0 }}
          accessibilityLayer={false}
        >
          <Bar dataKey="count" fill="currentColor" isAnimationActive={false} barSize={6} />
        </BarChart>
      </TooltipTrigger>
      <TooltipContent>
        <div>
          <strong>{summary}</strong>
          {data
            .filter((d) => d.count)
            .map((d) => (
              <div key={d.start}>
                {d.start} · {d.count}
              </div>
            ))}
        </div>
      </TooltipContent>
    </Tooltip>
  )
}
