import {
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormArray,
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import * as L from 'leaflet';

import { TripService } from '../../../core/services/trip.service';
import { ZoneDto } from '../../../core/models/zone.model';
import { CreateTripRequest } from '../../../core/models/trip.model';

interface StopFormValue {
  zoneId: number | null;
  sequence: number;
}

@Component({
  selector: 'app-trip-create',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './trip-create.component.html',
  styleUrl: './trip-create.component.css',
})
export class TripCreateComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  readonly tripService = inject(TripService);

  // Signal-based template query and Leaflet instance holders
  private readonly mapContainer = viewChild<ElementRef<HTMLDivElement>>('routePreviewMap');
  private readonly mapInstance = signal<L.Map | null>(null);
  private readonly previewLayer = signal<L.LayerGroup | null>(null);

  readonly tripForm: FormGroup = this.fb.group(
    {
      reference: ['', [Validators.required, Validators.maxLength(50)]],
      customerId: [null as number | null, [Validators.required]],
      customerName: ['', [Validators.required, Validators.maxLength(150)]],
      customerPhone: ['', [Validators.required, Validators.maxLength(30)]],
      customerEmail: ['', [Validators.required, Validators.email, Validators.maxLength(150)]],
      plannedStart: ['', [Validators.required]],
      expectedArrival: ['', [Validators.required]],
      stops: this.fb.array([], [this.atLeastOneDeliveryStopValidator()]),
    },
    { validators: [this.dateRangeValidator()] },
  );

  get stopsArray(): FormArray<FormGroup> {
    return this.tripForm.get('stops') as FormArray<FormGroup>;
  }

  // Bridge Reactive Form events and values to signals for zoneless change detection
  readonly formEvents = toSignal(this.tripForm.events);

  private readonly customerIdValue = toSignal(this.tripForm.get('customerId')!.valueChanges, {
    initialValue: null as number | null,
  });

  private readonly stopsValues = toSignal(this.stopsArray.valueChanges, {
    initialValue: [] as StopFormValue[],
  });

  readonly hasSelectedCustomer = computed(() => this.customerIdValue() !== null);

  constructor() {
    // Initialize Leaflet map once the viewChild container becomes available
    effect(() => {
      const containerEl = this.mapContainer()?.nativeElement;
      if (containerEl && !untracked(() => this.mapInstance())) {
        const map = L.map(containerEl, {
          center: [31.9539, 35.9106], // Default center: Amman, Jordan
          zoom: 10,
        });

        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
          attribution: '&copy; OpenStreetMap contributors',
        }).addTo(map);

        const layerGroup = L.layerGroup().addTo(map);
        this.mapInstance.set(map);
        this.previewLayer.set(layerGroup);
      }
    });

    // Prune invalid customer Delivery stops whenever eligible zones reload
    effect(() => {
      const zones = this.tripService.eligibleZones();
      untracked(() => {
        this.pruneInvalidCustomerStops(zones);
      });
    });

    // Reactively redraw route markers, geofence circles, and polyline on stop/zone changes
    effect(() => {
      const map = this.mapInstance();
      const layerGroup = this.previewLayer();
      const zones = this.tripService.eligibleZones();
      const stops = this.stopsValues();

      if (!map || !layerGroup) return;

      untracked(() => {
        this.renderRoutePreview(map, layerGroup, stops, zones);
      });
    });

    // Clean up Leaflet instance on component destruction
    this.destroyRef.onDestroy(() => {
      this.mapInstance()?.remove();
    });
  }

  ngOnInit(): void {
    this.tripService.clearError();
    this.tripService.clearEligibleZones();
    this.setDefaultSchedule();
    this.tripService.loadActiveCustomers();
    this.addStop();
  }

  private setDefaultSchedule(): void {
    const start = new Date();
    start.setHours(start.getHours() + 1, 0, 0, 0);
    const arrival = new Date(start.getTime() + 3 * 60 * 60 * 1000);

    this.tripForm.patchValue({
      plannedStart: this.toLocalDateTimeInput(start),
      expectedArrival: this.toLocalDateTimeInput(arrival),
    });
  }

  private toLocalDateTimeInput(date: Date): string {
    const pad = (n: number) => n.toString().padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(
      date.getDate(),
    )}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
  }

  /**
   * Populates editable trip contact fields and loads eligible zones for the selected customer.
   */
  onCustomerChange(): void {
    const selectedId = Number(this.tripForm.get('customerId')?.value);
    const customer = this.tripService.activeCustomers().find((c) => c.id === selectedId);

    if (!customer) {
      this.tripService.clearEligibleZones();
      this.tripForm.patchValue({
        customerName: '',
        customerPhone: '',
        customerEmail: '',
      });
      return;
    }

    // Copy customer contact details into an editable snapshot scoped to this trip (FR-10)
    this.tripForm.patchValue({
      customerName: customer.name,
      customerPhone: customer.phone,
      customerEmail: customer.email,
    });

    this.tripService.loadEligibleZonesForCustomer(customer.id);
  }

  /**
   * Removes Delivery stops belonging to a previously selected customer while preserving Warehouses.
   */
  private pruneInvalidCustomerStops(validZones: ZoneDto[]): void {
    const validIds = new Set(validZones.map((z) => z.id));

    for (let i = this.stopsArray.length - 1; i >= 0; i--) {
      const zoneId = Number(this.stopsArray.at(i).get('zoneId')?.value);
      if (zoneId && !validIds.has(zoneId)) {
        this.stopsArray.removeAt(i);
      }
    }

    if (this.stopsArray.length === 0) {
      this.addStop();
    } else {
      this.recalculateSequences();
    }
  }

  addStop(): void {
    const stopGroup = this.fb.group({
      zoneId: [null as number | null, [Validators.required]],
      sequence: [this.stopsArray.length + 1, [Validators.required, Validators.min(1)]],
    });

    this.stopsArray.push(stopGroup);
    this.stopsArray.updateValueAndValidity();
  }

  removeStop(index: number): void {
    if (this.stopsArray.length <= 1) return;
    this.stopsArray.removeAt(index);
    this.recalculateSequences();
  }

  moveStop(index: number, direction: -1 | 1): void {
    const targetIndex = index + direction;
    if (targetIndex < 0 || targetIndex >= this.stopsArray.length) return;

    const current = this.stopsArray.at(index);
    this.stopsArray.removeAt(index);
    this.stopsArray.insert(targetIndex, current);
    this.recalculateSequences();
  }

  onStopZoneSelected(): void {
    this.stopsArray.updateValueAndValidity();
  }

  private recalculateSequences(): void {
    this.stopsArray.controls.forEach((ctrl, idx) => {
      ctrl.get('sequence')?.setValue(idx + 1, { emitEvent: false });
    });
    this.stopsArray.updateValueAndValidity();
  }

  getZoneById(zoneId: number | null): ZoneDto | undefined {
    if (!zoneId) return undefined;
    return this.tripService.eligibleZones().find((z) => z.id === Number(zoneId));
  }

  /**
   * Validates that expectedArrival is strictly later than plannedStart.
   */
  private dateRangeValidator(): ValidatorFn {
    return (group: AbstractControl): ValidationErrors | null => {
      const start = group.get('plannedStart')?.value;
      const arrival = group.get('expectedArrival')?.value;
      if (!start || !arrival) return null;

      return new Date(arrival) > new Date(start) ? null : { invalidDateRange: true };
    };
  }

  /**
   * Validates that the route includes at least one Delivery stop for the selected customer (FR-10).
   */
  private atLeastOneDeliveryStopValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const array = control as FormArray;
      if (!array || array.length === 0) {
        return { emptyStops: true };
      }

      const zones = this.tripService.eligibleZones();
      const hasDelivery = array.controls.some((ctrl) => {
        const zoneId = Number(ctrl.get('zoneId')?.value);
        const zone = zones.find((z) => z.id === zoneId);
        return zone?.type === 'Delivery';
      });

      return hasDelivery ? null : { missingDeliveryStop: true };
    };
  }

  onSubmit(): void {
    this.tripService.clearError();

    if (this.tripForm.invalid) {
      this.tripForm.markAllAsTouched();
      return;
    }

    const raw = this.tripForm.getRawValue();

    const payload: CreateTripRequest = {
      reference: raw.reference.trim(),
      customerId: Number(raw.customerId),
      customerName: raw.customerName?.trim() || null,
      customerPhone: raw.customerPhone?.trim() || null,
      customerEmail: raw.customerEmail?.trim() || null,
      plannedStart: new Date(raw.plannedStart).toISOString(),
      expectedArrival: new Date(raw.expectedArrival).toISOString(),
      stops: raw.stops.map((s: StopFormValue, idx: number) => ({
        zoneId: Number(s.zoneId),
        sequence: idx + 1,
      })),
    };

    this.tripService.createTrip(payload, (createdTrip) => {
      this.router.navigate(['/trips', createdTrip.id]);
    });
  }

  /**
   * Renders numbered stop markers, geofence radius circles, and connecting route polyline.
   */
  private renderRoutePreview(
    map: L.Map,
    layerGroup: L.LayerGroup,
    stops: StopFormValue[],
    zones: ZoneDto[],
  ): void {
    layerGroup.clearLayers();
    const latLngs: L.LatLngExpression[] = [];

    stops.forEach((stop, idx) => {
      const zone = zones.find((z) => z.id === Number(stop.zoneId));
      if (!zone) return;

      const pos: L.LatLngExpression = [zone.latitude, zone.longitude];
      latLngs.push(pos);

      const isDelivery = zone.type === 'Delivery';
      const badgeColor = isDelivery ? '#138161' : '#266ed8';

      const icon = L.divIcon({
        className: 'custom-stop-marker',
        html: `<div style="background:${badgeColor};color:#fff;width:28px;height:28px;border-radius:50%;display:flex;align-items:center;justify-content:center;font-weight:700;border:2px solid #fff;box-shadow:0 2px 5px rgba(0,0,0,.3);">${idx + 1}</div>`,
        iconSize: [28, 28],
        iconAnchor: [14, 14],
      });

      L.marker(pos, { icon })
        .bindPopup(`<strong>#${idx + 1} ${zone.name}</strong><br/>Type: ${zone.type}`)
        .addTo(layerGroup);

      L.circle(pos, {
        radius: zone.radiusMeters,
        color: badgeColor,
        fillOpacity: 0.12,
        weight: 1.5,
      }).addTo(layerGroup);
    });

    if (latLngs.length > 1) {
      L.polyline(latLngs, {
        color: '#266ed8',
        weight: 3,
        dashArray: '6, 8',
      }).addTo(layerGroup);
    }

    if (latLngs.length > 0) {
      const bounds = L.latLngBounds(latLngs);
      map.fitBounds(bounds, { padding: [40, 40], maxZoom: 14 });
    }
  }
}
