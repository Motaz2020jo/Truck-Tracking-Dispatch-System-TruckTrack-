import { Component,ElementRef, OnDestroy,OnInit,  ViewChild,  computed,  effect,  inject,  signal,} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import * as L from 'leaflet';
import { CustomersService } from '../../../core/services/customer.service';
import { ZonesService } from '../../../core/services/zone.service';
import { CreateZoneDto, ZoneDto } from '../../../core/models/zone.model';

const DEFAULT_LAT = 32.5568;
const DEFAULT_LNG = 35.8469;
const DEFAULT_RADIUS = 250;

@Component({
  selector: 'app-customer-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, ReactiveFormsModule],
  templateUrl: './customer-detail.component.html',
  styleUrls: [
    '../../../shared/style/crud-page.css',
    './customer-detail.component.css',
  ],
})
export class CustomerDetailComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);

  readonly customersService = inject(CustomersService);
  readonly zonesService = inject(ZonesService);


  readonly selectedCustomer = this.customersService.selectedCustomer;

  @ViewChild('customerMap') private mapEl?: ElementRef<HTMLDivElement>;

  private map: L.Map | null = null;
  private zonesLayer = L.layerGroup();
  private pickMarker: L.CircleMarker | null = null;

  readonly customerId = signal<number>(0);
  readonly isAddZoneOpen = signal<boolean>(false);

  readonly deliveryZones = computed<ZoneDto[]>(() =>
    this.zonesService
      .zones()
      .filter((z) => this.zonesService.normalizeZoneType(z.type) === 'Delivery'),
  );

  readonly addZoneForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    latitude: [DEFAULT_LAT, [Validators.required, Validators.min(-90), Validators.max(90)]],
    longitude: [DEFAULT_LNG, [Validators.required, Validators.min(-180), Validators.max(180)]],
    radiusMeters: [DEFAULT_RADIUS, [Validators.required, Validators.min(10), Validators.max(50000)]],
  });

  constructor() {
    effect(() => {
      const zones = this.deliveryZones();
      const isLoading = this.zonesService.isLoading();
      if (isLoading) return;

      queueMicrotask(() => this.renderMap(zones));
    });
  }

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const id = Number(params.get('id'));
      if (!id || Number.isNaN(id)) {
        return;
      }

      this.customerId.set(id);
      this.isAddZoneOpen.set(false);
      this.clearPickMarker();
      this.zonesLayer.clearLayers();

      this.customersService.clearSelectedCustomer();
      this.customersService.clearError();
      this.zonesService.clearError();

      this.customersService.loadCustomerById(id);
      this.loadDeliveryZones(id);
    });
  }

  loadDeliveryZones(customerId: number): void {
    this.zonesService.loadZones({
      customerId,
      type: 'Delivery',
      pageNumber: 1,
      pageSize: 100,
    });
  }

  toggleAddZoneForm(): void {
    const next = !this.isAddZoneOpen();
    this.isAddZoneOpen.set(next);

    if (next) {
      this.zonesService.clearError();
      setTimeout(() => this.map?.invalidateSize(), 50);
    } else {
      this.clearPickMarker();
    }
  }

  submitZone(): void {
    const customerId = this.customerId();
    if (this.addZoneForm.invalid || !customerId) {
      this.addZoneForm.markAllAsTouched();
      return;
    }

    const raw = this.addZoneForm.getRawValue();
    const payload: CreateZoneDto = {
      name: raw.name.trim(),
      type: 'Delivery',
      customerId,
      latitude: Number(raw.latitude),
      longitude: Number(raw.longitude),
      radiusMeters: Number(raw.radiusMeters),
    };

    this.zonesService.createZone(payload, () => {
      this.isAddZoneOpen.set(false);
      this.clearPickMarker();
      this.addZoneForm.reset({
        name: '',
        latitude: DEFAULT_LAT,
        longitude: DEFAULT_LNG,
        radiusMeters: DEFAULT_RADIUS,
      });
      this.loadDeliveryZones(customerId);
    });
  }

  focusZoneOnMap(zone: ZoneDto): void {
    if (!this.map) return;
    this.map.setView([zone.latitude, zone.longitude], 15, { animate: true });
  }

  private clearPickMarker(): void {
    this.pickMarker?.remove();
    this.pickMarker = null;
  }

  private renderMap(zones: ZoneDto[]): void {
    const container = this.mapEl?.nativeElement;
    if (!container) return;

    if (!this.map) {
      this.map = L.map(container).setView([DEFAULT_LAT, DEFAULT_LNG], 12);

      L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '&copy; OpenStreetMap contributors',
      }).addTo(this.map);

      this.zonesLayer.addTo(this.map);

      this.map.on('click', (e: L.LeafletMouseEvent) => {
        if (!this.isAddZoneOpen()) return;

        const lat = Number(e.latlng.lat.toFixed(6));
        const lng = Number(e.latlng.lng.toFixed(6));

        this.addZoneForm.patchValue({ latitude: lat, longitude: lng });

        this.clearPickMarker();
        this.pickMarker = L.circleMarker([lat, lng], {
          radius: 7,
          color: '#0f172a',
          fillColor: '#f59e0b',
          fillOpacity: 0.95,
        }).addTo(this.map!);
      });
    }

    this.zonesLayer.clearLayers();
    const bounds = L.latLngBounds([]);

    for (const zone of zones) {
      const circle = L.circle([zone.latitude, zone.longitude], {
        radius: zone.radiusMeters,
        color: '#2563eb',
        fillColor: '#3b82f6',
        fillOpacity: 0.2,
        weight: 2,
      })
        .bindPopup(`<strong>${zone.name}</strong><br/>Radius: ${zone.radiusMeters} m`)
        .addTo(this.zonesLayer);

      bounds.extend(circle.getBounds());
    }

    this.map.invalidateSize();

    if (bounds.isValid()) {
      this.map.fitBounds(bounds, { padding: [24, 24] });
    }
  }

  ngOnDestroy(): void {
    this.customersService.clearSelectedCustomer();
    this.clearPickMarker();
    this.zonesLayer.clearLayers();
    this.map?.remove();
    this.map = null;
  }
}