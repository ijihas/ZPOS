// Grey shimmer block used while data loads; static when reduced motion is preferred.
export function Skeleton({ className = '' }: { className?: string }) {
  return <div aria-hidden="true" className={`animate-pulse rounded-md bg-gray-200/80 motion-reduce:animate-none ${className}`} />
}
