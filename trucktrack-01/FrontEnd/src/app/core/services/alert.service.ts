import { inject, Injectable, signal } from "@angular/core";
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from "../../../environments/environment";
import { Alert, AlertStatus, ResolveAlertRequest } from "../models/alert.model";
import { Observable } from "rxjs";

@Injectable({
    providedIn: 'root'
})

export class AlertService {
    private readonly http = inject(HttpClient);
    private readonly apiUrl = signal(environment.apiUrl);

    getAlerts(status?:AlertStatus, tripId?:number) : Observable<Alert[]> {
        let httpParams = new HttpParams(); 
        if(status){
            httpParams = httpParams.set('status', status);
        }
        if(tripId !== undefined){
            httpParams = httpParams.set('tripId', tripId);
        }
        return this.http.get<Alert[]>(`${this.apiUrl()}/Alerts`, {params: httpParams});
    }

    acknowledgeAlert(id:number) : Observable<{message: string}> {
        return this.http.patch<{message: string}>(`${this.apiUrl()}/Alerts/${id}/acknowledge`, null);
    }

    resolveAlert(id:number, request: ResolveAlertRequest) : Observable<{message: string}> {
        return this.http.patch<{message: string}>(`${this.apiUrl()}/Alerts/${id}/resolve`, request);
    }
}