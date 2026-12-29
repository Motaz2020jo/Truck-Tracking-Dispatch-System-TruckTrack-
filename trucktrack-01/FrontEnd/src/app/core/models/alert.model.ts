export type AlertType = 'Speeding' | 'RestrictedZone';
export type AlertStatus = 'Open' | 'Acknowledged' | 'Resolved';

export interface Alert {
    alertId: number;
    tripId: number;
    tripReference: string | null;
    truckPlateNumber: string | null;
    driverName: string | null;
    type: AlertType;
    status: AlertStatus;
    message: string;
    latitude: number;
    longitude: number;
    createdAt: string;
    handledByName: string | null;
    resolutionNote: string | null;
}

export interface ResolveAlertRequest {
    note: string;
}