export interface CustomerDto {
  id: number;
  name: string;
  phone: string;
  email: string;
  isActive: boolean;
}
export interface Customer {
  id: number;
  name: string;
  phone: string;
  email: string;
  isActive: boolean;
}

export interface CreateCustomerRequest {
  name: string;
  phone: string;
  email: string;
  isActive: boolean;
}

export interface UpdateCustomerRequest {
  name: string;
  phone: string;
  email: string;
  isActive: boolean;
}

export interface CustomerQueryParams {
  search?: string;
  isActive?: boolean;
  sortBy?: string;
  sortDescending?: boolean;
  pageNumber?: number;
  pageSize?: number;
}