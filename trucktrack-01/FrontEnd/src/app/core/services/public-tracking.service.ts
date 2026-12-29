import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PublicTripTrackingDto } from '../models/trip.model';

@Injectable({
  providedIn: 'root',
})
export class PublicTrackingService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/Trips/track`;

  getTrackingByToken(token: string): Observable<PublicTripTrackingDto> {
    const normalizedToken = token.trim().toLowerCase();
    return this.http.get<PublicTripTrackingDto>(
      `${this.baseUrl}/${encodeURIComponent(normalizedToken)}`,
    );
  }
}
