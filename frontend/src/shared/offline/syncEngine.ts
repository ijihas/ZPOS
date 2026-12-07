// Sync engine stub: will push the outbox and pull server changes (via /api/sync) on an interval.
const INTERVAL_MS = 15_000

let timer: ReturnType<typeof setInterval> | undefined

export async function syncOnce(): Promise<void> {
  if (!navigator.onLine) return
  // TODO: push pending outbox entries to /api/sync/push, then pull changes since the last checkpoint.
}

export function startSync(): void {
  if (timer) return
  timer = setInterval(() => void syncOnce(), INTERVAL_MS)
  window.addEventListener('online', onOnline)
}

export function stopSync(): void {
  clearInterval(timer)
  timer = undefined
  window.removeEventListener('online', onOnline)
}

function onOnline() {
  void syncOnce()
}
