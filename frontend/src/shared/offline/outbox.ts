// Client-side outbox: records local writes so the sync engine can push them when online.
import { db, type OutboxEntry } from './db'

export async function enqueue(entity: string, op: OutboxEntry['op'], id: string, payload: unknown): Promise<void> {
  await db.outbox.add({ id, entity, op, payload, createdAt: new Date().toISOString(), attempts: 0 })
}

export function pending(limit = 50): Promise<OutboxEntry[]> {
  return db.outbox.orderBy('seq').limit(limit).toArray()
}

export async function acknowledge(seqs: number[]): Promise<void> {
  await db.outbox.bulkDelete(seqs)
}
