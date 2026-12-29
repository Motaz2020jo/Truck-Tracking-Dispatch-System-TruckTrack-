import {AfterViewInit,Component,ElementRef,OnDestroy,ViewChild,effect,inject,signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import * as L from 'leaflet';
import { CustomersService } from '../../../core/services/customer.service';
import { ZonesService } from '../../../core/services/zone.service';
import { ZoneDto, ZoneType } from '../../../core/models/zone.model';
import { PaginationBarComponent } from '../../../shared/components/pagination-bar/pagination-bar.component';
import { SortHeaderComponent } from '../../../shared/components/sort-header/sort-header.component';

const DEFAULT_LAT = 32.5568;
const DEFAULT_LNG = 35.8469;
const DEFAULT_RADIUS = 500;

@Component({
  selector: 'app-zone-list',
  standalone: true,
  imports: [ReactiveFormsModule, PaginationBarComponent, SortHeaderComponent],
  templateUrl: './zone-list.component.html',
 styleUrls: [
    '../../../shared/style/crud-page.css',
    './zone-list.component.css',
  ],
})
export class ZoneListComponent implements AfterViewInit, OnDestroy {
  readonly zonesService = inject(ZonesService);
  readonly customersService = inject(CustomersService);
  private readonly fb = inject(FormBuilder);

  protected readonly Number = Number;

  @ViewChild('zoneMapContainer') private mapContainer?: ElementRef<HTMLDivElement>;

  private map: L.Map | null = null;
  private marker: L.CircleMarker | null = null;
  private circle: L.Circle | null = null;

  readonly zoneTypes: ZoneType[] = ['Delivery', 'Warehouse', 'Restricted'];
  readonly pageSizes: number[] = [10, 20, 50];

  readonly draftSearch = signal<string>('');
  readonly draftType = signal<ZoneType | ''>('');
  readonly draftCustomerId = signal<number | null>(null);

  readonly appliedSearch = signal<string>('');
  readonly appliedType = signal<ZoneType | ''>('');
  readonly appliedCustomerId = signal<number | null>(null);

  readonly sortBy = signal<string>('');
  readonly sortDescending = signal<boolean | undefined>(undefined);

  readonly isFormOpen = signal<boolean>(false);
  readonly editingZone = signal<ZoneDto | null>(null);

  readonly zoneForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    type: ['Delivery' as ZoneType, [Validators.required]],
    customerId: [null as number | null],
    latitude: [DEFAULT_LAT, [Validators.required, Validators.min(-90), Validators.max(90)]],
    longitude: [DEFAULT_LNG, [Validators.required, Validators.min(-180), Validators.max(180)]],
    radiusMeters: [DEFAULT_RADIUS, [Validators.required, Validators.min(0.1)]],
  });

  constructor() {
    this.zoneForm.controls.type.valueChanges.subscribe((type) => {
      this.syncCustomerControlWithType(type);
      this.updateMapCircle();
    });

    this.zoneForm.controls.latitude.valueChanges.subscribe(() => this.updateMapFromForm());
    this.zoneForm.controls.longitude.valueChanges.subscribe(() => this.updateMapFromForm());
    this.zoneForm.controls.radiusMeters.valueChanges.subscribe(() => this.updateMapCircle());

    effect(() => {
      const open = this.isFormOpen();
      if (open) {
        setTimeout(() => this.initMap(), 0);
      } else {
        this.destroyMap();
      }
    });

    this.customersService.loadCustomers({ pageNumber: 1, pageSize: 50 });
    this.reloadZones(1);
  }

  ngAfterViewInit(): void {
    if (this.isFormOpen()) {
      this.initMap();
    }
  }

  ngOnDestroy(): void {
    this.destroyMap();
  }

  private resetFormFields(): void {
    this.zoneForm.reset({
      name: '',
      type: 'Delivery',
      customerId: null,
      latitude: DEFAULT_LAT,
      longitude: DEFAULT_LNG,
      radiusMeters: DEFAULT_RADIUS,
    });
    this.syncCustomerControlWithType('Delivery');
    this.zoneForm.markAsPristine();
    this.zoneForm.markAsUntouched();
    this.zoneForm.updateValueAndValidity();
  }

  private syncCustomerControlWithType(type: ZoneType): void {
    const ctrl = this.zoneForm.controls.customerId;
    if (type === 'Delivery') {
      ctrl.enable({ emitEvent: false });
      ctrl.setValidators([Validators.required, Validators.min(1)]);
    } else {
      ctrl.setValue(null, { emitEvent: false });
      ctrl.clearValidators();
      ctrl.disable({ emitEvent: false });
    }
    ctrl.updateValueAndValidity({ emitEvent: false });
  }

  private initMap(): void {
    if (!this.mapContainer?.nativeElement || this.map) {
      return;
    }

    const lat = Number(this.zoneForm.controls.latitude.value) || DEFAULT_LAT;
    const lng = Number(this.zoneForm.controls.longitude.value) || DEFAULT_LNG;

    this.map = L.map(this.mapContainer.nativeElement).setView([lat, lng], 13);

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap contributors',
    }).addTo(this.map);

    this.map.on('click', (e: L.LeafletMouseEvent) => {
      const clickedLat = Number(e.latlng.lat.toFixed(6));
      const clickedLng = Number(e.latlng.lng.toFixed(6));
      this.zoneForm.patchValue({
        latitude: clickedLat,
        longitude: clickedLng,
      });
    });

    this.updateMapFromForm(true);
  }

  private updateMapFromForm(recenter = false): void {
    if (!this.map) return;

    const lat = Number(this.zoneForm.controls.latitude.value);
    const lng = Number(this.zoneForm.controls.longitude.value);
    if (Number.isNaN(lat) || Number.isNaN(lng)) return;

    const latLng: L.LatLngExpression = [lat, lng];

    if (!this.marker) {
      this.marker = L.circleMarker(latLng, {
        radius: 6,
        color: '#2563eb',
        fillColor: '#2563eb',
        fillOpacity: 0.9,
      }).addTo(this.map);
    } else {
      this.marker.setLatLng(latLng);
    }

    this.updateMapCircle();

    if (recenter) {
      this.map.setView(latLng, 13);
    }
  }

  private updateMapCircle(): void {
    if (!this.map) return;

    const lat = Number(this.zoneForm.controls.latitude.value);
    const lng = Number(this.zoneForm.controls.longitude.value);
    const radius = Number(this.zoneForm.controls.radiusMeters.value) || 100;
    const type = this.zoneForm.controls.type.value;

    if (Number.isNaN(lat) || Number.isNaN(lng)) return;

    const isRestricted = type === 'Restricted';
    const color = isRestricted ? '#dc2626' : '#2563eb';
    const fillColor = isRestricted ? '#ef4444' : '#3b82f6';

    if (!this.circle) {
      this.circle = L.circle([lat, lng], {
        radius,
        color,
        fillColor,
        fillOpacity: 0.18,
        weight: 2,
      }).addTo(this.map);
    } else {
      this.circle.setLatLng([lat, lng]);
      this.circle.setRadius(radius);
      this.circle.setStyle({ color, fillColor });
    }
  }

  private destroyMap(): void {
    if (this.map) {
      this.map.remove();
      this.map = null;
      this.marker = null;
      this.circle = null;
    }
  }

  reloadZones(page = 1): void {
    const effectiveCustomerId =
      this.appliedType() && this.appliedType() !== 'Delivery' ? null : this.appliedCustomerId();

    this.zonesService.loadZones({
      pageNumber: page,
      pageSize: this.zonesService.pageSize(),
      search: this.appliedSearch(),
      type: this.appliedType(),
      customerId: effectiveCustomerId,
      sortBy: this.sortBy(),
      sortDescending: this.sortDescending(),
    });
  }

  applyFilters(): void {
    this.appliedSearch.set(this.draftSearch());
    const nextType = this.draftType();
    this.appliedType.set(nextType);
    if (nextType && nextType !== 'Delivery') {
      this.draftCustomerId.set(null);
      this.appliedCustomerId.set(null);
    } else {
      this.appliedCustomerId.set(this.draftCustomerId());
    }
    this.reloadZones(1);
  }

  clearFilters(): void {
    this.draftSearch.set('');
    this.draftType.set('');
    this.draftCustomerId.set(null);
    this.appliedSearch.set('');
    this.appliedType.set('');
    this.appliedCustomerId.set(null);
    this.sortBy.set('');
    this.sortDescending.set(undefined);
    this.reloadZones(1);
  }

  onSortToggle(event: {
    field?: string;
    sortBy?: string;
    sortDescending?: boolean;
    descending?: boolean;
  }): void {
    const field = event.field ?? event.sortBy ?? '';
    if (!field) {
      return;
    }

    if (this.sortBy() !== field) {
      this.sortBy.set(field);
      this.sortDescending.set(event.sortDescending ?? event.descending ?? false);
    } else {
      this.sortDescending.set(!this.sortDescending());
    }

    this.reloadZones(1);
  }

  goToPage(page: number): void {
    this.reloadZones(page);
  }

  onPageSizeChange(newSize: number): void {
    this.zonesService.loadZones({
      pageNumber: 1,
      pageSize: newSize,
      search: this.appliedSearch(),
      type: this.appliedType(),
      customerId:
        this.appliedType() && this.appliedType() !== 'Delivery' ? null : this.appliedCustomerId(),
      sortBy: this.sortBy(),
      sortDescending: this.sortDescending(),
    });
  }

  openCreateForm(): void {
    this.editingZone.set(null);
    this.resetFormFields();
    this.isFormOpen.set(true);
  }

  openEditForm(zone: ZoneDto): void {
    const normalizedType = this.zonesService.normalizeZoneType(zone.type);
    this.editingZone.set(zone);
    this.zoneForm.reset({
      name: zone.name,
      type: normalizedType,
      customerId: normalizedType === 'Delivery' ? zone.customerId : null,
      latitude: zone.latitude,
      longitude: zone.longitude,
      radiusMeters: zone.radiusMeters,
    });
    this.syncCustomerControlWithType(normalizedType);
    this.zoneForm.markAsPristine();
    this.zoneForm.markAsUntouched();
    this.isFormOpen.set(true);
  }

  closeForm(): void {
    this.resetFormFields();
    this.isFormOpen.set(false);
    this.editingZone.set(null);
  }

  submitForm(): void {
    if (this.zoneForm.invalid) {
      this.zoneForm.markAllAsTouched();
      return;
    }

    const raw = this.zoneForm.getRawValue();
    const isDelivery = raw.type === 'Delivery';

    const dto = {
      name: raw.name.trim(),
      type: raw.type,
      customerId: isDelivery && raw.customerId != null ? Number(raw.customerId) : null,
      latitude: Number(raw.latitude),
      longitude: Number(raw.longitude),
      radiusMeters: Number(raw.radiusMeters),
    };

    const editing = this.editingZone();

    if (editing) {
      this.zonesService.updateZone(editing.id, dto, () => {
        this.closeForm();
        this.reloadZones(this.zonesService.pageNumber());
      });
    } else {
      this.zonesService.createZone(dto, () => {
        this.closeForm();
        this.reloadZones(1);
      });
    }
  }

  deleteZone(zone: ZoneDto): void {
    if (!confirm(`Delete zone "${zone.name}"?`)) {
      return;
    }

    this.zonesService.deleteZone(zone.id, () => {
      const nextPage =
        this.zonesService.zones().length === 1 && this.zonesService.pageNumber() > 1
          ? this.zonesService.pageNumber() - 1
          : this.zonesService.pageNumber();
      this.reloadZones(nextPage);
    });
  }

  getCustomerDisplay(zone: ZoneDto): string {
    if (this.zonesService.normalizeZoneType(zone.type) !== 'Delivery') {
      return '—';
    }
    if (zone.customerName) {
      return zone.customerName;
    }
    const found = this.customersService.customers().find((c) => c.id === zone.customerId);
    return found ? found.name : `#${zone.customerId ?? ''}`;
  }
}