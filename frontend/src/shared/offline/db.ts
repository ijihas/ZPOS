// Local IndexedDB (Dexie) schema for offline-first data; tables mirror server entities by Id.
import Dexie, { type EntityTable } from 'dexie'

export type LocalProduct = { id: string; tenantId: string; name: string; price: number; updatedAt: string }
export type LocalCustomer = { id: string; tenantId: string; name: string; phone?: string; updatedAt: string }
export type LocalOrder = { id: string; tenantId: string; number: string; status: string; total: number; updatedAt: string }

/** A local change waiting to be pushed to the server. */
export type OutboxEntry = {
  seq?: number
  id: string
  entity: string
  op: 'upsert' | 'delete'
  payload: unknown
  createdAt: string
  attempts: number
}

export type SyncState = { key: string; value: string }

export const db = new Dexie('possaas') as Dexie & {
  products: EntityTable<LocalProduct, 'id'>
  customers: EntityTable<LocalCustomer, 'id'>
  orders: EntityTable<LocalOrder, 'id'>
  outbox: EntityTable<OutboxEntry, 'seq'>
  syncState: EntityTable<SyncState, 'key'>
}

db.version(1).stores({
  products: 'id, tenantId, name, updatedAt',
  customers: 'id, tenantId, name, phone, updatedAt',
  orders: 'id, tenantId, number, status, updatedAt',
  outbox: '++seq, id, entity, createdAt',
  syncState: 'key',
})
