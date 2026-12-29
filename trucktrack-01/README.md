# TruckTrack

TruckTrack is a full-stack truck tracking and fleet management system built using ASP.NET Core Web API and Angular.

The system allows administrators and dispatchers to manage trucks, customers, delivery trips, and geographical zones. It also provides real-time truck tracking, automatic violation detection, alert management, and Excel trip reports.

The backend follows Onion Architecture principles and uses PostgreSQL for data persistence.

## Features

- **Authentication and Authorization:** Secure authentication using JWT and role-based access control.
- **Dashboard:** Overview of fleet operations.
- **Trip Management:** Create, manage, and monitor delivery trips.
- **Truck Management:** Manage truck information.
- **Customer Management:** Manage customer information.
- **Driver Trips:** Allow drivers to access their assigned trips.
- **Live Truck Tracking:** Monitor truck locations on an interactive map using Leaflet.
- **Real-Time Updates:** Receive truck location updates using SignalR without refreshing the page.
- **GPS Simulation:** Simulate truck movement and send location updates through a dedicated console application.
- **Automatic Alerts:** Detect speeding and restricted-zone violations.
- **Alert Management:** Acknowledge and resolve alerts with resolution notes.
- **Zone Management:** Manage delivery, warehouse, and restricted geographical zones.
- **Stop Arrival Detection:** Automatically detect truck arrival at delivery stops using geographical distance calculations.
- **Public Tracking:** Provide public trip tracking functionality.
- **Audit Logs:** Review recorded system activities.
- **Excel Reports:** Export trip reports using ClosedXML.

## Screenshots

### 1. Home Page
![Home Page](screenshots/1.png)

### 2. Login
![Login](screenshots/2.png)

### 3. Reset Password
![Reset Password](screenshots/3.png)

### 4. Admin Dashboard
![Admin Dashboard](screenshots/4.png)

### 5. Profile
![Profile](screenshots/5.png)

### 6. Live Map
![Live Map](screenshots/6.png)

### 7. Trips
![Trips](screenshots/7.png)

### 8. Creating a Trip
![Creating a Trip](screenshots/8.png)

### 9. Alerts
![Alerts](screenshots/9.png)

### 10. Trucks
![Trucks](screenshots/10.png)

### 11. Customers
![Customers](screenshots/11.png)

### 12. Zones
![Zones](screenshots/12.png)

### 13. Users
![Users](screenshots/13.png)

### 14. Audit Logs
![Audit Logs](screenshots/14.png)

### 15. Driver Trips
![Driver Trips](screenshots/15.png)

### 16. Driver Dashboard
![Driver Dashboard](screenshots/16.png)


## Technology Stack

### Backend
- C#
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Npgsql
- JWT Authentication
- SignalR
- FluentValidation
- ClosedXML

### Frontend
- Angular 21.2.32
- TypeScript
- Bootstrap
- RxJS
- Leaflet
- SignalR Client
- HTML5
- CSS3

### GPS and Routing
- GPS Simulation
- OSRM
- Haversine Formula

## Project Structure

The repository contains four backend projects and a separate Angular frontend application.

```text
TruckTrack/
│
├── TruckTrack.Api/
│   ├── Controllers/
│   ├── Hubs/
│   ├── Middleware/
│   ├── Services/
│   ├── Properties/
│   ├── wwwroot/
│   ├── appsettings.json
│   └── Program.cs
│
├── TruckTrack.Core/
│   ├── DTOs/
│   ├── Entities/
│   ├── Exceptions/
│   ├── Mappings/
│   ├── Repository/
│   ├── Security/
│   ├── Service/
│   ├── Settings/
│   ├── Storage/
│   ├── Utilities/
│   └── Validators/
│
├── TruckTrack.GpsSimulator/
│   ├── Helper/
│   ├── Models/
│   └── Program.cs
│
├── TruckTrack.Infra/
│   ├── Data/
│   ├── Migrations/
│   ├── Repository/
│   ├── Security/
│   ├── Service/
│   └── Storage/
│
└── FrontEnd/
    └── src/
        └── app/
            ├── core/
            ├── features/
            │   ├── alerts/
            │   ├── audit-logs/
            │   ├── auth/
            │   ├── customers/
            │   ├── dashboard/
            │   ├── driver-trips/
            │   ├── home/
            │   ├── live-map/
            │   ├── profile/
            │   ├── public-tracking/
            │   ├── trips/
            │   ├── trucks/
            │   ├── users/
            │   └── zones/
            ├── layout/
            ├── shared/
            ├── app.config.ts
            └── app.routes.ts
```

## Prerequisites

Before running the project, make sure you have installed:

- [.NET SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/)
- [Angular CLI](https://angular.dev/tools/cli)
- [PostgreSQL](https://www.postgresql.org/)
- [Visual Studio](https://visualstudio.microsoft.com/)
- [Git](https://git-scm.com/)

## Getting Started

### Clone the Repository

```bash
git clone <repository-url>
cd TruckTrack
```

## Backend Setup

### Database Configuration

Make sure PostgreSQL is running and configure the database connection string in:

```text
TruckTrack.Api/appsettings.json
```

Update the connection string according to your local PostgreSQL configuration.

### Run the Backend

Open the TruckTrack solution in Visual Studio and set `TruckTrack.Api` as the startup project.

Alternatively, run the following commands from the repository root:

```bash
dotnet restore
dotnet run --project TruckTrack.Api
```

The API will start using the URL configured in the project's launch settings.

## Frontend Setup

Navigate to the Angular application directory:

```bash
cd FrontEnd
```

### Install Dependencies

```bash
npm install
```

### Development Server

To start the local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to:

```text
http://localhost:4200/
```

The application will automatically reload whenever you modify any of the source files.

### Building

To build the frontend application, run:

```bash
ng build
```

This will compile the application and store the build artifacts in the `dist/` directory.

### Running Unit Tests

To execute unit tests, run:

```bash
ng test
```

## GPS Simulator

The `TruckTrack.GpsSimulator` project is a console application used to simulate truck movement and GPS location updates.

To run the simulator:

1. Make sure the backend API is running.
2. Run the `TruckTrack.GpsSimulator` project.
3. Log in using valid Driver credentials.
4. Select the desired simulation scenario.

The simulator supports:

- Speeding simulation.
- Restricted-zone entry simulation.
- GPS location updates every two seconds.
- Road-based route generation using OSRM.

## Real-Time Tracking

TruckTrack uses SignalR to deliver real-time truck location updates to authorized users.

The Angular application uses Leaflet to display truck markers, routes, and geographical zones on the live map.

## API Documentation

The backend API documentation is available through Swagger in the Development environment.

Swagger can be used to explore API endpoints and test backend functionality.

## Additional Resources

- [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli)
- [ASP.NET Core Documentation](https://learn.microsoft.com/en-us/aspnet/core/)
- [Entity Framework Core Documentation](https://learn.microsoft.com/en-us/ef/core/)
- [PostgreSQL Documentation](https://www.postgresql.org/docs/)
- [SignalR Documentation](https://learn.microsoft.com/en-us/aspnet/core/signalr/)
- [Leaflet Documentation](https://leafletjs.com/reference.html)
- [OSRM Documentation](https://project-osrm.org/docs/)

