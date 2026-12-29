import { Injectable, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';
import { Subject } from 'rxjs';
import { ActiveTruckLocation } from '../models/active-truck-location.model';
import { Alert } from '../models/alert.model';

@Injectable({
    providedIn: 'root'
})
export class SignalRService {
    private hubConnection!: HubConnection;
    private readonly hubUrl = environment.locationHubUrl;

    private readonly authService = inject(AuthService);

    private readonly truckLocationSubject = new Subject<ActiveTruckLocation>();
    readonly truckLocation$ = this.truckLocationSubject.asObservable();

    private readonly alertSubject = new Subject<Alert>();
    readonly alert$ = this.alertSubject.asObservable();

    private createConnection(): void {
        this.hubConnection = new HubConnectionBuilder()
        .withUrl(this.hubUrl, {
            accessTokenFactory: () => this.authService.getToken() ?? ''
        }).withAutomaticReconnect().build();
    }

    async startConnection() {
        try {
            if(!this.hubConnection){
                this.createConnection();
            }

            if (this.hubConnection.state === HubConnectionState.Disconnected) {
                this.listenToTruckLocationUpdates();
                this.listenToAlertUpdates();
                await this.hubConnection.start();
            }
        }
        catch(error) {
            console.error('SignalR connection failed:', error);
        }
    }

    async stopConnection(): Promise<void> {
        if (this.hubConnection) {
            await this.hubConnection.stop();
        }
    }

    listenToTruckLocationUpdates() {
        this.hubConnection.off('TruckLocationUpdated');
        this.hubConnection.on('TruckLocationUpdated', (location: ActiveTruckLocation) => {
            this.truckLocationSubject.next(location);
        });
    }

    listenToAlertUpdates(): void {
        this.hubConnection.off('AlertToDispatchers');

        this.hubConnection.on('AlertToDispatchers', (alert: Alert) => {
            console.log('SignalR Alert Received:', alert);
            this.alertSubject.next(alert);
        });
    }
}