using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Infra.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // 1. Ensure 3 core roles exist
        var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
        var dispatcherRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Dispatcher");
        var driverRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Driver");

        if (adminRole is null || dispatcherRole is null || driverRole is null)
        {
            if (adminRole is null)
            {
                adminRole = new Role { Name = "Admin" };
                await context.Roles.AddAsync(adminRole);
            }

            if (dispatcherRole is null)
            {
                dispatcherRole = new Role { Name = "Dispatcher" };
                await context.Roles.AddAsync(dispatcherRole);
            }

            if (driverRole is null)
            {
                driverRole = new Role { Name = "Driver" };
                await context.Roles.AddAsync(driverRole);
            }

            await context.SaveChangesAsync();
        }

        // 2. Seed 9 demo users (1 Admin, 2 Dispatchers, 6 Drivers)
        var defaultPassword = BCrypt.Net.BCrypt.HashPassword("Pass@123");

        var desiredUsers = new List<User>
        {
            new()
            {
                RoleId = adminRole.Id,
                FullName = "System Admin",
                Email = "admin@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000001",
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = dispatcherRole.Id,
                FullName = "Main Dispatcher",
                Email = "dispatcher@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000002",
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = dispatcherRole.Id,
                FullName = "Sara Dispatcher",
                Email = "dispatcher2@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000012",
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = driverRole.Id,
                FullName = "Ahmad Driver",
                Email = "driver1@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000003",
                LicenceNumber = "DRV-1001",
                LicenceExpiry = DateTime.UtcNow.AddYears(2),
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = driverRole.Id,
                FullName = "Khaled Driver",
                Email = "driver2@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000004",
                LicenceNumber = "DRV-1002",
                LicenceExpiry = DateTime.UtcNow.AddYears(2),
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = driverRole.Id,
                FullName = "Omar Driver",
                Email = "driver3@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000005",
                LicenceNumber = "DRV-1003",
                LicenceExpiry = DateTime.UtcNow.AddYears(2),
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = driverRole.Id,
                FullName = "Yousef Driver",
                Email = "driver4@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000006",
                LicenceNumber = "DRV-1004",
                LicenceExpiry = DateTime.UtcNow.AddYears(2),
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = driverRole.Id,
                FullName = "Tariq Driver",
                Email = "driver5@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000007",
                LicenceNumber = "DRV-1005",
                LicenceExpiry = DateTime.UtcNow.AddYears(2),
                IsActive = true,
                MustChangePassword = false
            },
            new()
            {
                RoleId = driverRole.Id,
                FullName = "Zaid Driver",
                Email = "driver6@trucktrack.com",
                PasswordHash = defaultPassword,
                PhoneNumber = "+962790000008",
                LicenceNumber = "DRV-1006",
                LicenceExpiry = DateTime.UtcNow.AddYears(2),
                IsActive = true,
                MustChangePassword = false
            }
        };

        var existingEmails = await context.Users
            .Select(u => u.Email.ToLower())
            .ToListAsync();

        var missingUsers = desiredUsers
            .Where(u => !existingEmails.Contains(u.Email.ToLower()))
            .ToList();

        if (missingUsers.Count > 0)
        {
            await context.Users.AddRangeAsync(missingUsers);
        }

        // 3. Seed 6 trucks
        var desiredTrucks = new List<Truck>
        {
            new() { PlateNumber = "50-12345", Model = "Mercedes Actros", CapacityTons = 20, Status = TruckStatus.Available },
            new() { PlateNumber = "50-67890", Model = "Volvo FH16", CapacityTons = 25, Status = TruckStatus.Available },
            new() { PlateNumber = "50-24680", Model = "Scania R500", CapacityTons = 22, Status = TruckStatus.Available },
            new() { PlateNumber = "50-13579", Model = "MAN TGX", CapacityTons = 18, Status = TruckStatus.OnTrip },
            new() { PlateNumber = "50-98765", Model = "DAF XF", CapacityTons = 24, Status = TruckStatus.OnTrip },
            new() { PlateNumber = "50-54321", Model = "Iveco S-Way", CapacityTons = 19, Status = TruckStatus.Maintenance }
        };

        var existingPlates = await context.Trucks
            .Select(t => t.PlateNumber)
            .ToListAsync();

        var missingTrucks = desiredTrucks
            .Where(t => !existingPlates.Contains(t.PlateNumber))
            .ToList();

        if (missingTrucks.Count > 0)
        {
            await context.Trucks.AddRangeAsync(missingTrucks);
        }

        // 4. Seed 4 customers (Customers 1, 3, 4 active; Customer 2 inactive for negative tests)
        var desiredCustomers = new List<Customer>
        {
            new()
            {
                Name = "Al-Ofoq Trading Co.",
                Phone = "+962791112233",
                Email = "logistics@alofoq.com",
                IsActive = true
            },
            new()
            {
                Name = "Petra Logistics (Inactive)",
                Phone = "+962794445566",
                Email = "info@petra-inactive.com",
                IsActive = false
            },
            new()
            {
                Name = "Jordan Express Supplies",
                Phone = "+962797778899",
                Email = "ops@jordanexpress.jo",
                IsActive = true
            },
            new()
            {
                Name = "Amman Cold Chain Co.",
                Phone = "+962798889900",
                Email = "dispatch@ammancold.jo",
                IsActive = true
            }
        };

        var existingCustomerNames = await context.Customers
            .Select(c => c.Name)
            .ToListAsync();

        var missingCustomers = desiredCustomers
            .Where(c => !existingCustomerNames.Contains(c.Name))
            .ToList();

        if (missingCustomers.Count > 0)
        {
            await context.Customers.AddRangeAsync(missingCustomers);
        }

        await context.SaveChangesAsync();

        var customer1 = await context.Customers.FirstAsync(c => c.Name == "Al-Ofoq Trading Co.");
        var customer2 = await context.Customers.FirstAsync(c => c.Name == "Petra Logistics (Inactive)");
        var customer3 = await context.Customers.FirstAsync(c => c.Name == "Jordan Express Supplies");
        var customer4 = await context.Customers.FirstAsync(c => c.Name == "Amman Cold Chain Co.");

        // 5. Seed 10 zones (2 Warehouses, 2 Restricted, and at least 1 Delivery zone per customer)
        var desiredZones = new List<Zone>
        {
            // 2 Warehouse zones (CustomerId must be null)
            new() { Name = "Main Warehouse - Sahab", Type = ZoneType.Warehouse, CustomerId = null, Latitude = 31.8711, Longitude = 36.0048, RadiusMeters = 300 },
            new() { Name = "North Logistics Warehouse - Irbid", Type = ZoneType.Warehouse, CustomerId = null, Latitude = 32.5410, Longitude = 35.8620, RadiusMeters = 350 },

            // 2 Restricted zones (CustomerId must be null)
            new() { Name = "Downtown Restricted Area", Type = ZoneType.Restricted, CustomerId = null, Latitude = 31.9515, Longitude = 35.9393, RadiusMeters = 400 },
            new() { Name = "Aqaba Port Restricted Corridor", Type = ZoneType.Restricted, CustomerId = null, Latitude = 29.5267, Longitude = 35.0078, RadiusMeters = 500 },

            // 6 Delivery zones covering all 4 customers
            new() { Name = "Al-Ofoq Branch - Amman", Type = ZoneType.Delivery, CustomerId = customer1.Id, Latitude = 31.9539, Longitude = 35.9106, RadiusMeters = 250 },
            new() { Name = "Al-Ofoq Branch - Irbid", Type = ZoneType.Delivery, CustomerId = customer1.Id, Latitude = 32.5568, Longitude = 35.8469, RadiusMeters = 250 },
            new() { Name = "Petra Branch - Zarqa", Type = ZoneType.Delivery, CustomerId = customer2.Id, Latitude = 32.0728, Longitude = 36.0880, RadiusMeters = 250 },
            new() { Name = "Jordan Express Hub - Marka", Type = ZoneType.Delivery, CustomerId = customer3.Id, Latitude = 31.9765, Longitude = 35.9840, RadiusMeters = 250 },
            new() { Name = "Jordan Express Depot - Karak", Type = ZoneType.Delivery, CustomerId = customer3.Id, Latitude = 31.1853, Longitude = 35.7048, RadiusMeters = 300 },
            new() { Name = "Amman Cold Chain Facility - Sweileh", Type = ZoneType.Delivery, CustomerId = customer4.Id, Latitude = 32.0235, Longitude = 35.8439, RadiusMeters = 250 }
        };

        var existingZoneNames = await context.Zones
            .IgnoreQueryFilters()
            .Select(z => z.Name)
            .ToListAsync();

        var missingZones = desiredZones
            .Where(z => !existingZoneNames.Contains(z.Name))
            .ToList();

        if (missingZones.Count > 0)
        {
            await context.Zones.AddRangeAsync(missingZones);
            await context.SaveChangesAsync();
        }

        // 6. Seed 54 trips across all statuses spread over the last 30 days, with pings and alerts
        if (await context.Trips.AnyAsync())
        {
            await SeedNotificationsAsync(context, dispatcherRole.Id);
            return;
        }

        var dispatchers = await context.Users
            .Where(u => u.RoleId == dispatcherRole.Id)
            .OrderBy(u => u.Id)
            .ToListAsync();

        var drivers = await context.Users
            .Where(u => u.RoleId == driverRole.Id)
            .OrderBy(u => u.Id)
            .ToListAsync();

        var trucks = await context.Trucks
            .OrderBy(t => t.Id)
            .ToListAsync();

        var warehouses = await context.Zones
            .Where(z => z.Type == ZoneType.Warehouse)
            .OrderBy(z => z.Id)
            .ToListAsync();

        var restrictedZones = await context.Zones
            .Where(z => z.Type == ZoneType.Restricted)
            .OrderBy(z => z.Id)
            .ToListAsync();

        var activeCustomers = new[] { customer1, customer3, customer4 };
        var deliveryZonesByCustomer = new Dictionary<int, List<Zone>>();
        foreach (var cust in activeCustomers)
        {
            deliveryZonesByCustomer[cust.Id] = await context.Zones
                .Where(z => z.Type == ZoneType.Delivery && z.CustomerId == cust.Id)
                .OrderBy(z => z.Id)
                .ToListAsync();
        }

        var now = DateTime.UtcNow;
        var trips = new List<Trip>();

        for (int i = 0; i < 54; i++)
        {
            var customer = activeCustomers[i % activeCustomers.Length];
            var custDeliveryZones = deliveryZonesByCustomer[customer.Id];
            var primaryDelivery = custDeliveryZones[i % custDeliveryZones.Count];
            var secondaryDelivery = custDeliveryZones.Count > 1 ? custDeliveryZones[(i + 1) % custDeliveryZones.Count] : null;
            var warehouse = warehouses[i % warehouses.Count];

            TripStatus status;
            DateTime plannedStart;
            DateTime expectedArrival;
            DateTime? startedAt = null;
            DateTime? deliveredAt = null;
            DateTime? completedAt = null;
            int? truckId = null;
            int? driverId = null;
            string? cancelReason = null;

            if (i < 34)
            {
                status = TripStatus.Completed;
                int daysAgo = i < 20 ? (i % 14) + 1 : 15 + (i % 15);
                plannedStart = now.Date.AddDays(-daysAgo).AddHours(7 + (i % 5));
                expectedArrival = plannedStart.AddHours(4);
                startedAt = plannedStart.AddMinutes(10);

                bool isLate = i % 7 == 0;
                deliveredAt = isLate ? expectedArrival.AddMinutes(35) : expectedArrival.AddMinutes(-20);
                completedAt = deliveredAt.Value.AddHours(1);

                truckId = trucks[i % 3].Id;
                driverId = drivers[i % 4].Id;
            }
            else if (i < 39)
            {
                status = TripStatus.Delivered;
                int daysAgo = i % 2;
                plannedStart = now.Date.AddDays(-daysAgo).AddHours(6 + (i % 3));
                expectedArrival = plannedStart.AddHours(4);
                startedAt = plannedStart.AddMinutes(5);
                deliveredAt = expectedArrival.AddMinutes(-15);

                truckId = trucks[i % 3].Id;
                driverId = drivers[i % 4].Id;
            }
            else if (i < 41)
            {
                status = TripStatus.InTransit;
                int idx = i - 39;
                plannedStart = now.AddHours(-2);
                expectedArrival = now.AddHours(2);
                startedAt = now.AddHours(-1).AddMinutes(-45);

                truckId = trucks[3 + idx].Id;
                driverId = drivers[3 + idx].Id;
            }
            else if (i < 46)
            {
                status = TripStatus.Dispatched;
                int idx = i - 41;
                plannedStart = now.AddHours(1 + idx * 2);
                expectedArrival = plannedStart.AddHours(4);

                truckId = trucks[idx % 3].Id;
                driverId = drivers[idx % drivers.Count].Id;
            }
            else if (i < 51)
            {
                status = TripStatus.Planned;
                int idx = i - 46;
                plannedStart = now.AddHours(3 + idx * 3);
                expectedArrival = plannedStart.AddHours(5);

                if (idx >= 3)
                {
                    truckId = trucks[idx % 3].Id;
                    driverId = drivers[(idx + 1) % drivers.Count].Id;
                }
            }
            else
            {
                status = TripStatus.Cancelled;
                int idx = i - 51;
                plannedStart = now.Date.AddDays(-(3 + idx * 6)).AddHours(9);
                expectedArrival = plannedStart.AddHours(4);
                cancelReason = idx switch
                {
                    0 => "Customer rescheduled shipment to next week.",
                    1 => "Road closure due to severe weather conditions.",
                    _ => "Order quantity updated; replaced with a new trip."
                };
            }

            var stops = new List<TripStop>
            {
                new()
                {
                    ZoneId = warehouse.Id,
                    Sequence = 1,
                    ArrivedAt = startedAt
                },
                new()
                {
                    ZoneId = primaryDelivery.Id,
                    Sequence = 2,
                    ArrivedAt = deliveredAt?.AddMinutes(-25),
                    ReceiverName = (status == TripStatus.Delivered || status == TripStatus.Completed) ? "Mohammad Al-Khatib" : null,
                    PodPhotoUrl = (status == TripStatus.Delivered || status == TripStatus.Completed) ? "/Images/Pods/sample-pod-1.jpg" : null
                }
            };

            if (secondaryDelivery is not null && i % 3 == 0)
            {
                stops.Add(new TripStop
                {
                    ZoneId = secondaryDelivery.Id,
                    Sequence = 3,
                    ArrivedAt = deliveredAt,
                    ReceiverName = (status == TripStatus.Delivered || status == TripStatus.Completed) ? "Rami Haddad" : null,
                    PodPhotoUrl = (status == TripStatus.Delivered || status == TripStatus.Completed) ? "/Images/Pods/sample-pod-2.jpg" : null
                });
            }

            var trip = new Trip
            {
                Reference = $"TRP-2026-{(i + 1):D4}",
                CustomerId = customer.Id,
                CustomerName = customer.Name,
                CustomerPhone = customer.Phone,
                CustomerEmail = customer.Email,
                TruckId = truckId,
                DriverId = driverId,
                PlannedStart = plannedStart,
                ExpectedArrival = expectedArrival,
                StartedAt = startedAt,
                DeliveredAt = deliveredAt,
                CompletedAt = completedAt,
                Status = status,
                TrackingToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant(),
                CancelReason = cancelReason,
                Stops = stops
            };

            if (startedAt.HasValue && (status == TripStatus.InTransit || status == TripStatus.Delivered || status == TripStatus.Completed))
            {
                int pingCount = 6;
                for (int p = 0; p < pingCount; p++)
                {
                    double fraction = (double)(p + 1) / pingCount;
                    double lat = warehouse.Latitude + (primaryDelivery.Latitude - warehouse.Latitude) * fraction;
                    double lng = warehouse.Longitude + (primaryDelivery.Longitude - warehouse.Longitude) * fraction;
                    double speed = (p == 3 && i % 4 == 0) ? 104.5 : 65.0 + (p * 3);

                    DateTime pingTime = status == TripStatus.InTransit
                        ? now.AddMinutes(-(pingCount - p) * 2)
                        : startedAt.Value.AddMinutes((p + 1) * 20);

                    trip.LocationPings.Add(new LocationPing
                    {
                        Latitude = Math.Round(lat, 6),
                        Longitude = Math.Round(lng, 6),
                        SpeedKmh = speed,
                        RecordedAt = pingTime
                    });
                }
            }

            if (status == TripStatus.InTransit)
            {
                var lastPing = trip.LocationPings.Last();
                bool isSpeeding = i == 39;
                trip.Alerts.Add(new Alert
                {
                    Type = isSpeeding ? AlertType.Speeding : AlertType.RestrictedZone,
                    Message = isSpeeding
                        ? "Speeding detected: 108.5 km/h (limit: 90 km/h)."
                        : $"Truck entered restricted zone '{restrictedZones[0].Name}'.",
                    Latitude = isSpeeding ? lastPing.Latitude : restrictedZones[0].Latitude,
                    Longitude = isSpeeding ? lastPing.Longitude : restrictedZones[0].Longitude,
                    Status = AlertStatus.Open,
                    CreatedAt = now.AddMinutes(-8)
                });
            }
            else if ((status == TripStatus.Completed || status == TripStatus.Delivered) && i % 3 == 0)
            {
                bool isSpeeding = i % 6 == 0;
                var alertStatus = i % 9 == 0 ? AlertStatus.Acknowledged : AlertStatus.Resolved;
                var handler = dispatchers[i % dispatchers.Count];

                trip.Alerts.Add(new Alert
                {
                    Type = isSpeeding ? AlertType.Speeding : AlertType.RestrictedZone,
                    Message = isSpeeding
                        ? "Speeding detected: 102.0 km/h (limit: 90 km/h)."
                        : $"Truck entered restricted zone '{restrictedZones[i % restrictedZones.Count].Name}'.",
                    Latitude = isSpeeding ? 31.9120 : restrictedZones[i % restrictedZones.Count].Latitude,
                    Longitude = isSpeeding ? 35.9550 : restrictedZones[i % restrictedZones.Count].Longitude,
                    Status = alertStatus,
                    CreatedAt = startedAt!.Value.AddMinutes(45),
                    HandledById = handler.Id,
                    ResolutionNote = alertStatus == AlertStatus.Resolved
                        ? "Contacted driver; speed reduced and route corrected."
                        : null
                });
            }

            trips.Add(trip);
        }

        await context.Trips.AddRangeAsync(trips);
        await context.SaveChangesAsync();

        // 7. Seed initial Notifications for Dispatchers and Drivers 
        await SeedNotificationsAsync(context, dispatcherRole.Id);
    }

    private static async Task SeedNotificationsAsync(AppDbContext context, int dispatcherRoleId)
    {
        if (await context.Notifications.AnyAsync())
            return;

        var dispatchers = await context.Users
            .Where(u => u.RoleId == dispatcherRoleId)
            .OrderBy(u => u.Id)
            .ToListAsync();

        var sampleInTransitTrip = await context.Trips
            .FirstOrDefaultAsync(t => t.Status == TripStatus.InTransit);
        var sampleDispatchedTrip = await context.Trips
            .FirstOrDefaultAsync(t => t.Status == TripStatus.Dispatched && t.DriverId != null);
        var sampleDeliveredTrip = await context.Trips
            .FirstOrDefaultAsync(t => t.Status == TripStatus.Delivered);

        var now = DateTime.UtcNow;
        var seededNotifications = new List<Notification>();

        foreach (var dispatcher in dispatchers)
        {
            if (sampleInTransitTrip is not null)
            {
                seededNotifications.Add(new Notification
                {
                    UserId = dispatcher.Id,
                    Title = "Trip Started",
                    Message = $"Trip {sampleInTransitTrip.Reference} ({sampleInTransitTrip.CustomerName}) is now In Transit.",
                    Link = $"/trips/{sampleInTransitTrip.Id}",
                    IsRead = false,
                    CreatedAt = now.AddMinutes(-30)
                });

                seededNotifications.Add(new Notification
                {
                    UserId = dispatcher.Id,
                    Title = "New Alert (Speeding)",
                    Message = $"Trip {sampleInTransitTrip.Reference}: Speeding detected: 108.5 km/h (limit: 90 km/h).",
                    Link = "/live-map",
                    IsRead = false,
                    CreatedAt = now.AddMinutes(-8)
                });
            }

            if (sampleDeliveredTrip is not null)
            {
                seededNotifications.Add(new Notification
                {
                    UserId = dispatcher.Id,
                    Title = "Trip Delivered",
                    Message = $"Trip {sampleDeliveredTrip.Reference} ({sampleDeliveredTrip.CustomerName}) has been delivered.",
                    Link = $"/trips/{sampleDeliveredTrip.Id}",
                    IsRead = true,
                    CreatedAt = now.AddHours(-3)
                });
            }
        }

        if (sampleDispatchedTrip?.DriverId is not null)
        {
            seededNotifications.Add(new Notification
            {
                UserId = sampleDispatchedTrip.DriverId.Value,
                Title = "Trip Dispatched",
                Message = $"Trip {sampleDispatchedTrip.Reference} for {sampleDispatchedTrip.CustomerName} is ready to start.",
                Link = "/driver/trips",
                IsRead = false,
                CreatedAt = now.AddMinutes(-15)
            });
        }

        if (seededNotifications.Count > 0)
        {
            await context.Notifications.AddRangeAsync(seededNotifications);
            await context.SaveChangesAsync();
        }
    }
}