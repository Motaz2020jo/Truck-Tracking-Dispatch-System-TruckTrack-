export type ZoneType = 'Delivery' | 'Warehouse' | 'Restricted';

export interface ZoneDto {
  id: number;
  name: string;
  type: ZoneType;
  latitude: number;
  longitude: number;
  radiusMeters: number;
  customerId: number | null;
  customerName: string | null;
}

export interface CreateZoneDto {
  name: string | null;
  type: ZoneType | null;
  latitude: number | null;
  longitude: number | null;
  radiusMeters: number | null;
  customerId: number | null;
}

export interface UpdateZoneDto {
  name: string | null;
  type: ZoneType | null;
  latitude: number | null;
  longitude: number | null;
  radiusMeters: number | null;
  customerId: number | null;
}

export interface ZoneQueryParameters {
  pageNumber?: number;
  pageSize?: number;
  search?: string;
  type?: ZoneType | '';
  customerId?: number | null;
  sortBy?: string;
  sortDescending?: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}