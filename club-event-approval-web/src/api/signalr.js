import * as signalR from '@microsoft/signalr'
import { getStoredToken } from './client'

export const createEventHubConnection = () => {
  const hubUrl = import.meta.env.VITE_HUB_URL || '/hubs/events'

  return new signalR.HubConnectionBuilder()
    .withUrl(hubUrl, {
      accessTokenFactory: () => getStoredToken() || '',
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .configureLogging(signalR.LogLevel.Warning)
    .build()
}
