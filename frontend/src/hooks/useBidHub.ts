import { useEffect, useRef } from 'react'
import * as signalR from '@microsoft/signalr'
import type { BidPlacedEvent } from '../types'

export function useBidHub(vehicleId: string, onBid: (evt: BidPlacedEvent) => void) {
  const connRef = useRef<signalR.HubConnection | null>(null)
  const onBidRef = useRef(onBid)
  onBidRef.current = onBid

  useEffect(() => {
    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/bid')
      .withAutomaticReconnect()
      .build()

    connRef.current = conn

    conn.on('BidPlaced', (evt: BidPlacedEvent) => onBidRef.current(evt))
    conn.onreconnected(() => conn.invoke('JoinVehicleGroup', vehicleId).catch(console.error))

    conn.start()
      .then(() => conn.invoke('JoinVehicleGroup', vehicleId))
      .catch(console.error)

    return () => {
      conn.invoke('LeaveVehicleGroup', vehicleId).catch(() => {})
      conn.stop()
    }
  }, [vehicleId])
}
