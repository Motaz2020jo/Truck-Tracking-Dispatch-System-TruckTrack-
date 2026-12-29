import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import {
  PodMatchResult,
  PodUploadHistoryDto,
  PodVerificationStatus,
  TripStopResponse,
} from '../../../../core/models/trip.model';
import { TripService } from '../../../../core/services/trip.service';
import { resolveBackendAssetUrl } from '../../../../core/utils/media-url.util';
import { extractApiErrorMessage } from '../../../../core/utils/http-error.util';

@Component({
  selector: 'app-pod-verification-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, RouterLink],
  templateUrl: './pod-verification-panel.component.html',
  styleUrl: './pod-verification-panel.component.css',
  host: {
    '(document:keydown.escape)': 'handleEscape()',
  },
})
export class PodVerificationPanelComponent {
  private readonly tripService = inject(TripService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tripId = input.required<number>();
  readonly tripStatus = input.required<string>();
  readonly stops = input.required<TripStopResponse[]>();
  readonly canManage = input<boolean>(false);

  readonly podUpdated = output<void>();

  readonly expandedStopIds = signal<Set<number>>(new Set());
  readonly brokenPhotoUrls = signal<Set<string>>(new Set());
  readonly lightboxPhotoUrl = signal<string | null>(null);

  readonly reverifyingStopId = signal<number | null>(null);
  readonly requestReuploadTarget = signal<TripStopResponse | null>(null);
  readonly reuploadNote = signal<string>('');
  readonly isSubmittingReupload = signal<boolean>(false);
  readonly actionSuccess = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);

  readonly deliveryStops = computed(() =>
    [...(this.stops() ?? [])]
      .filter((s) => s.zoneType === 'Delivery')
      .sort((a, b) => a.sequence - b.sequence),
  );

  readonly hasAttentionStops = computed(() =>
    this.deliveryStops().some(
      (s) =>
        s.podVerificationStatus === 'Pending' ||
        s.podVerificationStatus === 'Flagged' ||
        s.podVerificationStatus === 'Unavailable' ||
        s.podReuploadRequestedAt !== null,
    ),
  );

  readonly noteLength = computed(() => this.reuploadNote().length);
  readonly isNoteTooLong = computed(() => this.noteLength() > 500);

  getPhotoUrl(url?: string | null): string | null {
    return resolveBackendAssetUrl(url);
  }

  markPhotoBroken(url: string): void {
    this.brokenPhotoUrls.update((prev) => {
      const next = new Set(prev);
      next.add(url);
      return next;
    });
  }

  isPhotoBroken(url: string): boolean {
    return this.brokenPhotoUrls().has(url);
  }

  openLightbox(url?: string | null): void {
    const resolved = this.getPhotoUrl(url);
    if (resolved) {
      this.lightboxPhotoUrl.set(resolved);
    }
  }

  closeLightbox(): void {
    this.lightboxPhotoUrl.set(null);
  }

  handleEscape(): void {
    if (this.lightboxPhotoUrl()) {
      this.closeLightbox();
      return;
    }
    if (this.requestReuploadTarget() && !this.isSubmittingReupload()) {
      this.closeRequestReuploadModal();
    }
  }

  splitNotes(notes?: string | null): string[] {
    if (!notes?.trim()) return [];
    return notes
      .split('|')
      .map((part) => part.trim())
      .filter((part) => part.length > 0);
  }

  getSortedHistories(stop: TripStopResponse): PodUploadHistoryDto[] {
    return [...(stop.podHistories ?? [])].sort((a, b) => b.attemptNumber - a.attemptNumber);
  }

  isHistoryExpanded(stopId: number): boolean {
    return this.expandedStopIds().has(stopId);
  }

  toggleHistory(stopId: number): void {
    this.expandedStopIds.update((prev) => {
      const next = new Set(prev);
      if (next.has(stopId)) {
        next.delete(stopId);
      } else {
        next.add(stopId);
      }
      return next;
    });
  }

  canReverify(stop: TripStopResponse): boolean {
    return (
      this.canManage() &&
      Boolean(stop.podPhotoUrl) &&
      stop.podVerificationStatus !== 'Pending' &&
      this.reverifyingStopId() === null
    );
  }

  canRequestReupload(stop: TripStopResponse): boolean {
    return (
      this.canManage() &&
      Boolean(stop.podPhotoUrl) &&
      stop.podVerificationStatus !== 'Pending' &&
      !this.isSubmittingReupload()
    );
  }

  onReverify(stop: TripStopResponse): void {
    if (!this.canReverify(stop)) return;

    this.reverifyingStopId.set(stop.id);
    this.actionSuccess.set(null);
    this.actionError.set(null);

    this.tripService
      .reverifyPod(this.tripId(), stop.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.reverifyingStopId.set(null)),
      )
      .subscribe({
        next: () => {
          this.actionSuccess.set(
            `Re-verification queued for stop #${stop.sequence} (${stop.zoneName}). Status will refresh automatically.`,
          );
          this.podUpdated.emit();
        },
        error: (err: HttpErrorResponse) => {
          this.actionError.set(extractApiErrorMessage(err, 'Failed to queue POD re-verification.'));
        },
      });
  }

  openRequestReuploadModal(stop: TripStopResponse): void {
    if (!this.canRequestReupload(stop)) return;
    this.actionError.set(null);
    this.reuploadNote.set('');
    this.requestReuploadTarget.set(stop);
  }

  closeRequestReuploadModal(): void {
    if (this.isSubmittingReupload()) return;
    this.requestReuploadTarget.set(null);
    this.reuploadNote.set('');
  }

  submitRequestReupload(): void {
    const target = this.requestReuploadTarget();
    if (!target || this.isNoteTooLong() || this.isSubmittingReupload()) return;

    this.isSubmittingReupload.set(true);
    this.actionSuccess.set(null);
    this.actionError.set(null);

    this.tripService
      .requestPodReupload(this.tripId(), target.id, this.reuploadNote())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSubmittingReupload.set(false)),
      )
      .subscribe({
        next: () => {
          this.requestReuploadTarget.set(null);
          this.reuploadNote.set('');
          this.actionSuccess.set(
            `Re-upload requested for stop #${target.sequence} (${target.zoneName}).`,
          );
          this.podUpdated.emit();
        },
        error: (err: HttpErrorResponse) => {
          this.actionError.set(extractApiErrorMessage(err, 'Failed to request POD re-upload.'));
        },
      });
  }

  formatConfidence(confidence: number | null): string {
    if (confidence === null || confidence === undefined) return '—';
    return `${Math.round(confidence * 100)}%`;
  }

  getVerificationBadgeClass(status: PodVerificationStatus | null | undefined): string {
    switch (status) {
      case 'Verified':
        return 'bg-success-subtle text-success-emphasis border border-success-subtle';
      case 'Flagged':
        return 'bg-danger-subtle text-danger-emphasis border border-danger-subtle';
      case 'Pending':
        return 'bg-warning-subtle text-warning-emphasis border border-warning-subtle';
      case 'Unavailable':
        return 'bg-secondary-subtle text-secondary-emphasis border border-secondary-subtle';
      default:
        return 'bg-light text-secondary border';
    }
  }

  getConfidenceBadgeClass(status: PodVerificationStatus): string {
    switch (status) {
      case 'Verified':
        return 'bg-success-subtle text-success-emphasis border border-success-subtle';
      case 'Flagged':
        return 'bg-danger-subtle text-danger-emphasis border border-danger-subtle';
      default:
        return 'bg-light text-dark border';
    }
  }

  getMatchBadgeClass(result: PodMatchResult | null): string {
    switch (result) {
      case 'Match':
        return 'bg-success-subtle text-success-emphasis border border-success-subtle';
      case 'Mismatch':
        return 'bg-danger-subtle text-danger-emphasis border border-danger-subtle';
      case 'NotReadable':
        return 'bg-warning-subtle text-warning-emphasis border border-warning-subtle';
      default:
        return 'bg-light text-secondary border';
    }
  }

  getBoolBadgeClass(value: boolean | null): string {
    if (value === true)
      return 'bg-success-subtle text-success-emphasis border border-success-subtle';
    if (value === false) return 'bg-danger-subtle text-danger-emphasis border border-danger-subtle';
    return 'bg-light text-secondary border';
  }
}
