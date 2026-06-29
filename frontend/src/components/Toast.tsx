export interface ToastItem {
  id: string
  message: string
  type: 'bot' | 'info'
}

interface Props { toasts: ToastItem[] }

export function ToastStack({ toasts }: Props) {
  if (toasts.length === 0) return null
  return (
    <div className="fixed top-4 right-4 z-50 flex flex-col gap-2 items-end pointer-events-none">
      {toasts.map(t => (
        <div
          key={t.id}
          className="bg-slate-900 text-white px-4 py-3 rounded-lg text-sm shadow-lg animate-in fade-in slide-in-from-right-5 max-w-xs pointer-events-auto"
        >
          {t.message}
        </div>
      ))}
    </div>
  )
}
