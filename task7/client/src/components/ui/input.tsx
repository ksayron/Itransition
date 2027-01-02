import { Input as InputPrimitive } from "@base-ui/react/input"

export function Input(props: React.ComponentProps<"input">) {
  return <InputPrimitive className="control w-full" {...props} />
}
