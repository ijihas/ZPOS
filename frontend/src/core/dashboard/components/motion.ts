// Shared entrance animation: fade + slide up 8px with a small stagger; disabled for reduced motion.
import { useReducedMotion, type MotionProps } from 'framer-motion'

export function useFadeUp() {
  const reduce = useReducedMotion()
  return (index = 0): MotionProps =>
    reduce
      ? {}
      : {
          initial: { opacity: 0, y: 8 },
          animate: { opacity: 1, y: 0 },
          transition: { duration: 0.3, ease: 'easeOut', delay: index * 0.05 },
        }
}
