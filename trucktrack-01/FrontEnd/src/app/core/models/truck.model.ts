export type TruckStatus = 'Available' | 'OnTrip' | 'Maintenance';

export interface Truck {
  id: number;
  plateNumber: string;
  model: string;
  capacityTons: number;
  status: TruckStatus;
  photoUrl?: string | null;
}

export interface TruckUpdateInsertRequest {
  plateNumber: string;
  model: string;
  capacityTons: number;
  status?: TruckStatus | null;
  photoUrl?: string | null;
  photo?: File | null;
}

export interface TruckQueryParams {
  status?: TruckStatus | '';
  search?: string;
  sortBy?: string;
  sortDescending?: boolean;
  pageNumber?: number;
  pageSize?: number;
}