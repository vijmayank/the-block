import { useEffect, useRef } from 'react'
import * as signalR from '@microsoft/signalr'
import type { BidPlacedEvent } from '../types'

export function useGlobalBotFeed(onBotBid: (evt: BidPlacedEvent) => void) {
  const onBotBidRef = useRef(onBotBid)
  onBotBidRef.current = onBotBid

  useEffect(() => {
    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/bid')
      .withAutomaticReconnect()
      .build()

    conn.on('BotBidPlaced', (evt: BidPlacedEvent) => onBotBidRef.current(evt))
    conn.onreconnected(() => conn.invoke('JoinGlobalBotFeed').catch(console.error))

    conn.start()
      .then(() => conn.invoke('JoinGlobalBotFeed'))
      .catch(console.error)

    return () => {
      conn.invoke('LeaveGlobalBotFeed').catch(() => {})
      conn.stop()
    }
  }, [])
}
