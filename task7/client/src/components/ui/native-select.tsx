export function NativeSelect(props: React.ComponentProps<"select">) {
  return <select className="control" {...props} />
}

export function NativeSelectOption(props: React.ComponentProps<"option">) {
  return <option {...props} />
}
