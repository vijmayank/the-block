import { useState, useEffect, useCallback } from 'react'
import { ChevronLeft, ChevronRight } from 'lucide-react'

interface Props { images: string[]; alt: string }

export function ImageCarousel({ images, alt }: Props) {
  const [idx, setIdx] = useState(0)
  const [errors, setErrors] = useState<boolean[]>([])

  const prev = useCallback(
    () => setIdx(i => (i - 1 + images.length) % images.length),
    [images.length]
  )
  const next = useCallback(
    () => setIdx(i => (i + 1) % images.length),
    [images.length]
  )

  useEffect(() => {
    if (images.length <= 1) return
    const handleKey = (e: KeyboardEvent) => {
      if (e.key === 'ArrowLeft') prev()
      if (e.key === 'ArrowRight') next()
    }
    window.addEventListener('keydown', handleKey)
    return () => window.removeEventListener('keydown', handleKey)
  }, [images.length, prev, next])

  if (images.length === 0) {
    return (
      <div className="w-full aspect-video bg-gradient-to-br from-slate-200 to-slate-400 rounded-xl flex items-center justify-center">
        <span className="text-slate-500 text-sm">{alt}</span>
      </div>
    )
  }

  return (
    <div className="relative rounded-xl overflow-hidden group">
      {errors[idx]
        ? <div className="w-full aspect-video bg-gradient-to-br from-slate-200 to-slate-400 flex items-center justify-center">
            <span className="text-slate-500 text-sm">{alt}</span>
          </div>
        : <img
            src={images[idx]}
            alt={`${alt} photo ${idx + 1}`}
            className="w-full aspect-video object-cover"
            onError={() => setErrors(e => { const n = [...e]; n[idx] = true; return n })}
          />
      }

      {images.length > 1 && (
        <>
          <button
            onClick={e => { e.preventDefault(); prev() }}
            className="absolute left-3 top-1/2 -translate-y-1/2 bg-black/40 hover:bg-black/60 text-white rounded-full p-1.5 opacity-0 group-hover:opacity-100 transition-opacity"
            aria-label="Previous image"
          >
            <ChevronLeft size={18} />
          </button>
          <button
            onClick={e => { e.preventDefault(); next() }}
            className="absolute right-3 top-1/2 -translate-y-1/2 bg-black/40 hover:bg-black/60 text-white rounded-full p-1.5 opacity-0 group-hover:opacity-100 transition-opacity"
            aria-label="Next image"
          >
            <ChevronRight size={18} />
          </button>
          <div className="absolute top-3 right-3 bg-black/40 text-white text-xs px-2 py-0.5 rounded-full pointer-events-none">
            {idx + 1} / {images.length}
          </div>
          <div className="absolute bottom-3 left-0 right-0 flex justify-center gap-1.5 pointer-events-none">
            {images.map((_, i) => (
              <button
                key={i}
                onClick={e => { e.preventDefault(); setIdx(i) }}
                className={`w-2 h-2 rounded-full transition-colors pointer-events-auto ${i === idx ? 'bg-white' : 'bg-white/50'}`}
              />
            ))}
          </div>
        </>
      )}
    </div>
  )
}
