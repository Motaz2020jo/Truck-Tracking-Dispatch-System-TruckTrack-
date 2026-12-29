import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {AuditLogItem, AuditLogQuery, PagedResult} from '../models/audit-log.model';

@Injectable({
  providedIn: 'root',
})
export class AuditLogsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/AuditLogs`;

  getAuditLogs(query: AuditLogQuery = {}): Observable<PagedResult<AuditLogItem>> {
    let params = new HttpParams()
      .set('page', String(query.page ?? 1))
      .set('pageSize', String(query.pageSize ?? 20));

    if (query.userId != null && !Number.isNaN(query.userId)) {
      params = params.set('userId', String(query.userId));
    }

    const action = query.action?.trim();
    if (action) {
      params = params.set('action', action);
    }

    const fromDate = query.fromDate?.trim();
    if (fromDate) {
      params = params.set('fromDate', fromDate);
    }

    const toDate = query.toDate?.trim();
    if (toDate) {
      params = params.set('toDate', toDate);
    }

    return this.http.get<PagedResult<AuditLogItem>>(this.baseUrl, { params });
  }
}