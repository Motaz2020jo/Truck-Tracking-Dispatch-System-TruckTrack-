export interface AuditLogItem {
  id: number;
  userId: number;
  action: string;
  entityName: string;
  entityId: number;
  details?: string | null;
  timestamp: string;
}

export interface AuditLogQuery {
  userId?: number | null;
  action?: string | null;
  fromDate?: string | null;
  toDate?: string | null;   
  page?: number;
  pageSize?: number;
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