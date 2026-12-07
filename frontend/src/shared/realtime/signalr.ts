// SignalR connection helper for /hubs/live with automatic reconnect and token auth.
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { getAuthToken } from '@/shared/api/client'

let connection: HubConnection | null = null

export function getLiveConnection(): HubConnection {
  connection ??= new HubConnectionBuilder()
    .withUrl('/hubs/live', { accessTokenFactory: () => getAuthToken() ?? '' })
    .withAutomaticReconnect([0, 2_000, 5_000, 10_000, 30_000])
    .configureLogging(LogLevel.Warning)
    .build()
  return connection
}

/** Starts the connection, retrying the initial connect (automatic reconnect only covers later drops). */
export async function startLiveConnection(retryMs = 5_000): Promise<HubConnection> {
  const conn = getLiveConnection()
  if (conn.state !== HubConnectionState.Disconnected) return conn

  try {
    await conn.start()
  } catch {
    await new Promise((resolve) => setTimeout(resolve, retryMs))
    return startLiveConnection(retryMs)
  }
  return conn
}

export async function stopLiveConnection(): Promise<void> {
  await connection?.stop()
  connection = null
}
