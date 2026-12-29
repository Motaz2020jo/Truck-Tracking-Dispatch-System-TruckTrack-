export type TripStatus =
  'Planned' | 'Dispatched' | 'InTransit' | 'Delivered' | 'Completed' | 'Cancelled';

export type PublicTripStatus =
  'Planned' | 'Dispatched' | 'InTransit' | 'Delivered' | 'Completed' | 'Cancelled';

export type PodVerificationStatus = 'Pending' | 'Verified' | 'Flagged' | 'Unavailable';

export type PodMatchResult = 'Match' | 'Mismatch' | 'NotReadable';

export interface PodUploadHistoryDto {
  id: number;
  attemptNumber: number;
  photoUrl: string;
  submittedReceiverName: string;
  uploadedAt: string;
  verificationStatus: PodVerificationStatus;
  isClearImage: boolean | null;
  isDeliveryRelated: boolean | null;
  hasPackageOrSlip: boolean | null;
  extractedReceiverName: string | null;
  extractedDate: string | null;
  nameMatch: PodMatchResult | null;
  dateMatch: PodMatchResult | null;
  confidence: number | null;
  verificationReasons: string[];
  verifiedAt: string | null;
  reuploadRequestedAt: string | null;
  reuploadRequestNote: string | null;
}

export interface RequestPodReuploadRequest {
  note: string | null;
}

export interface TripStopRequest {
  zoneId: number;
  sequence: number;
}

export interface CreateTripRequest {
  reference: string;
  customerId: number;
  customerName: string | null;
  customerPhone: string | null;
  customerEmail: string | null;
  plannedStart: string;
  expectedArrival: string;
  stops: TripStopRequest[];
}

export interface TripStopResponse {
  id: number;
  zoneId: number;
  zoneName: string;
  zoneType: string;
  latitude: number;
  longitude: number;
  radiusMeters: number;
  sequence: number;
  arrivedAt: string | null;
  receiverName: string | null;
  podPhotoUrl: string | null;
  latestPodAttemptNumber: number;
  podVerificationStatus: PodVerificationStatus | null;
  podVerificationNotes: string | null;
  podVerifiedAt: string | null;
  podReuploadRequestedAt: string | null;
  podReuploadRequestNote: string | null;
  podHistories?: PodUploadHistoryDto[];
}

export interface TripResponse {
  id: number;
  reference: string;
  customerId: number;
  customerName: string;
  customerPhone: string;
  customerEmail: string;
  truckId: number | null;
  truckPlateNumber: string | null;
  driverId: number | null;
  driverName: string | null;
  plannedStart: string;
  expectedArrival: string;
  startedAt: string | null;
  deliveredAt: string | null;
  completedAt: string | null;
  status: TripStatus | string;
  trackingToken: string;
  cancelReason: string | null;
  stops: TripStopResponse[];
}

export interface TripFilterParams {
  pageNumber?: number;
  pageSize?: number;
  search?: string;
  status?: TripStatus | '';
  customerId?: number | null;
  driverId?: number | null;
  truckId?: number | null;
  fromDate?: string;
  toDate?: string;
  sortBy?: string;
  sortDescending?: boolean;
}

export interface AssignTripRequest {
  truckId: number;
  driverId: number;
}

export interface AvailableTruckOption {
  id: number;
  plateNumber: string;
  model: string;
  capacityTons: number;
  status: 'Available' | 'OnTrip' | 'Maintenance';
  photoUrl?: string | null;
}

export interface DriverOption {
  id: number;
  roleId: number;
  roleName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  photoUrl?: string | null;
  licenceNumber?: string | null;
  licenceExpiry?: string | null;
  isActive: boolean;
  mustChangePassword: boolean;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface TripLifecycleResponseDto {
  id: number;
  referenceNumber?: string;
  status: TripStatus;
  dispatchedAt?: string | null;
  startedAt?: string | null;
  completedAt?: string | null;
  cancelledAt?: string | null;
  message?: string;
}

export interface RealtimeTripUpdate {
  tripId: number;
  status?: TripStatus | string;
  title?: string;
  link?: string | null;
  receivedAt?: string;
  truckId?: number | null;
  truckPlateNumber?: string | null;
  driverId?: number | null;
  driverName?: string | null;
}

export interface TripAlertDto {
  id: number;
  type: string;
  status: string;
  message: string | null;
  createdAt: string;
}

export interface TripRoutePointDto {
  latitude: number;
  longitude: number;
  speedKmh: number;
  recordedAt: string;
}

export interface TripDetailsResponse extends TripResponse {
  alerts: TripAlertDto[];
  routePoints: TripRoutePointDto[];
}

export interface PublicTruckPositionDto {
  latitude: number;
  longitude: number;
  recordedAt: string;
}

export interface PublicTripStopDto {
  sequence: number;
  zoneName: string;
  zoneType: string;
  latitude: number;
  longitude: number;
  arrivedAt: string | null;
}

export interface PublicTripTrackingDto {
  reference: string;
  status: PublicTripStatus | string;
  expectedArrival: string;
  lastPosition: PublicTruckPositionDto | null;
  stops: PublicTripStopDto[];
}

export interface TripReplayPing {
  latitude: number;
  longitude: number;
  speedKmh: number;
  recordedAt: string;
}

export interface TripReplayAlert {
  id: number;
  type: string;
  message: string;
  status: string;
  timestamp: string;
}

export interface TripReplayResponse {
  tripId: number;
  pings: TripReplayPing[];
  alerts: TripReplayAlert[];
}