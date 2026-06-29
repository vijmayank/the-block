import { useState } from 'react'

interface Props { images: string[]; alt: string }

export function ImageCarousel({ images, alt }: Props) {
  const [idx, setIdx] = useState(0)
  const [errors, setErrors] = useState<boolean[]>([])

  if (images.length === 0) {
    return (
      <div className="w-full aspect-video bg-gradient-to-br from-slate-200 to-slate-400 rounded-xl flex items-center justify-center">
        <span className="text-slate-500 text-sm">{alt}</span>
      </div>
    )
  }

  return (
    <div className="relative rounded-xl overflow-hidden">
      {errors[idx]
        ? <div className="w-full aspect-video bg-gradient-to-br from-slate-200 to-slate-400 flex items-center justify-center">
            <span className="text-slate-500 text-sm">{alt}</span>
          </div>
        : <img src={images[idx]} alt={`${alt} photo ${idx + 1}`}
            className="w-full aspect-video object-cover"
            onError={() => setErrors(e => { const n = [...e]; n[idx] = true; return n })} />
      }
      {images.length > 1 && (
        <div className="absolute bottom-3 left-0 right-0 flex justify-center gap-1.5">
          {images.map((_, i) => (
            <button key={i} onClick={() => setIdx(i)}
              className={`w-2 h-2 rounded-full transition-colors ${i === idx ? 'bg-white' : 'bg-white/50'}`} />
          ))}
        </div>
      )}
    </div>
  )
}
