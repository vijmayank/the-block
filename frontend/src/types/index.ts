export interface VehicleListItem {
  id: string
  year: number
  make: string
  model: string
  trim?: string
  bodyStyle?: string
  exteriorColor?: string
  conditionGrade: number
  titleStatus: string
  city?: string
  province?: string
  currentBidAmount: number
  bidCount: number
  auctionEnd: string
  imageUrl?: string
  reservePrice?: number
  imageCount: number
  placeholderImages: string[]
}

export interface BidItem {
  id: number
  amount: number
  bidderName: string
  isBot: boolean
  placedAt: string
}

export interface VehicleDetail extends VehicleListItem {
  vin: string
  lot?: string
  interiorColor?: string
  engine?: string
  transmission?: string
  drivetrain?: string
  fuelType?: string
  odometerKm: number
  conditionReport?: string
  damageNotes: string[]
  auctionStart: string
  startingBid: number
  reservePrice?: number
  buyNowPrice?: number
  sellingDealership?: string
  recentBids: BidItem[]
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface BidPlacedEvent {
  vehicleId: string
  bidId: number
  amount: number
  bidderName: string
  isBot: boolean
  bidCount: number
  placedAt: string
  vehicleName: string
}

export interface VehicleFilters {
  search?: string
  makes?: string[]
  bodyStyles?: string[]
  fuelTypes?: string[]
  provinces?: string[]
  minPrice?: number
  maxPrice?: number
  minGrade?: number
  titleStatuses?: string[]
  sort?: string
  page?: number
  pageSize?: number
}
