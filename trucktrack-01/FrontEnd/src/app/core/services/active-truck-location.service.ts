import { inject, Injectable, signal } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { environment } from "../../../environments/environment";
import { Observable } from "rxjs";
import { ActiveTruckLocation } from "../models/active-truck-location.model";

@Injectable({
    providedIn: 'root'
})

export class ActiveTruckLocationService {
    private readonly http = inject(HttpClient);
    private readonly apiUrl = environment.apiUrl;

    getActiveTruckLocations() : Observable<ActiveTruckLocation[]>{
        return this.http.get<ActiveTruckLocation[]>(`${this.apiUrl}/Trips/in-transit/locations`);
    }
}
