export interface ActiveTruckLocation {
    tripId: number;
    truckId: number;
    truckPlateNumber: string;
    driverId: number;
    driverName: string;
    latitude: number;
    longitude: number;
    speedKmh: number;
    lastUpdateTime: string;
}