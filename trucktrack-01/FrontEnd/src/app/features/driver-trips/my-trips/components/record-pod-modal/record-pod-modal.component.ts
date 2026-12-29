import {
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { finalize } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TripResponse, TripStopResponse } from '../../../../../core/models/trip.model';
import { TripService } from '../../../../../core/services/trip.service';
import { extractApiErrorMessage } from '../../../../../core/utils/http-error.util';

const MAX_FILE_SIZE_BYTES = 5 * 1024 * 1024;
const ALLOWED_EXTENSIONS: readonly string[] = ['.jpg', '.jpeg', '.png', '.webp'];

export type PodModalMode = 'record' | 'reupload';

@Component({
  selector: 'app-record-pod-modal',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './record-pod-modal.component.html',
  styleUrl: './record-pod-modal.component.css',
  host: {
    '(document:keydown.escape)': 'onClose()',
  },
})
export class RecordPodModalComponent {
  private readonly fb = inject(FormBuilder);
  private readonly tripService = inject(TripService);
  private readonly destroyRef = inject(DestroyRef);

  readonly trip = input.required<TripResponse>();
  readonly stop = input.required<TripStopResponse>();
  readonly mode = input<PodModalMode>('record');

  readonly recorded = output<TripResponse>();
  readonly closed = output<void>();

  readonly podForm = this.fb.nonNullable.group({
    receiverName: [
      '',
      [Validators.required, this.nonWhitespaceValidator(), Validators.maxLength(150)],
    ],
  });

  readonly formEvents = toSignal(this.podForm.events);
  private readonly receiverNameValue = toSignal(this.podForm.controls.receiverName.valueChanges, {
    initialValue: '',
  });

  readonly receiverNameLength = computed(() => (this.receiverNameValue() ?? '').length);
  readonly isReupload = computed(() => this.mode() === 'reupload');

  readonly selectedFile = signal<File | null>(null);
  readonly previewUrl = signal<string | null>(null);
  readonly fileError = signal<string | null>(null);
  readonly apiError = signal<string | null>(null);
  readonly isSubmitting = signal(false);
  private lastInitializedKey: string | null = null;

  constructor() {
    effect(() => {
      const currentTripId = this.trip().id;
      const currentStop = this.stop();
      const currentMode = this.mode();
      const initKey = `${currentTripId}:${currentStop.id}:${currentMode}`;

      if (initKey === this.lastInitializedKey) {
        return;
      }
      this.lastInitializedKey = initKey;

      const initialName = currentMode === 'reupload' ? (currentStop.receiverName ?? '') : '';

      untracked(() => {
        this.podForm.reset({ receiverName: initialName });
        this.clearPhoto();
        this.apiError.set(null);
      });
    });

    this.destroyRef.onDestroy(() => {
      this.revokePreviewUrl();
    });
  }

  onFileSelected(event: Event): void {
    const inputEl = event.target as HTMLInputElement;
    const file = inputEl.files?.[0] ?? null;

    this.apiError.set(null);

    if (!file) {
      this.clearPhoto(inputEl);
      return;
    }

    const validationError = this.validateFile(file);
    if (validationError) {
      this.clearPhoto(inputEl);
      this.fileError.set(validationError);
      return;
    }

    this.revokePreviewUrl();
    this.fileError.set(null);
    this.selectedFile.set(file);
    this.previewUrl.set(URL.createObjectURL(file));
  }

  clearPhoto(inputEl?: HTMLInputElement): void {
    this.revokePreviewUrl();
    this.selectedFile.set(null);
    this.fileError.set(null);
    if (inputEl) {
      inputEl.value = '';
    }
  }

  onSubmit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.apiError.set(null);

    const file = this.selectedFile();
    const fileValidationError = file
      ? this.validateFile(file)
      : 'Proof of delivery photo is required.';

    if (fileValidationError) {
      this.fileError.set(fileValidationError);
    }

    if (this.podForm.invalid || fileValidationError || !file) {
      this.podForm.markAllAsTouched();
      return;
    }

    const receiverName = this.podForm.controls.receiverName.getRawValue().trim();
    const request$ = this.isReupload()
      ? this.tripService.reuploadProofOfDelivery(this.trip().id, this.stop().id, receiverName, file)
      : this.tripService.recordProofOfDelivery(this.trip().id, this.stop().id, receiverName, file);

    this.isSubmitting.set(true);
    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSubmitting.set(false)),
      )
      .subscribe({
        next: (updatedTrip) => {
          this.recorded.emit(updatedTrip);
        },
        error: (err: HttpErrorResponse) => {
          this.apiError.set(
            extractApiErrorMessage(
              err,
              this.isReupload()
                ? 'Unable to re-upload proof of delivery. Please verify your inputs and try again.'
                : 'Unable to record proof of delivery. Please verify your inputs and try again.',
            ),
          );
        },
      });
  }

  onClose(): void {
    if (!this.isSubmitting()) {
      this.closed.emit();
    }
  }

  onBackdropClick(event: MouseEvent): void {
    if (event.target === event.currentTarget && !this.isSubmitting()) {
      this.onClose();
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024 * 1024) {
      return `${Math.max(1, Math.round(bytes / 1024))} KB`;
    }
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }

  private nonWhitespaceValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const value = typeof control.value === 'string' ? control.value : '';
      return value.trim().length > 0 ? null : { whitespace: true };
    };
  }

  private validateFile(file: File): string | null {
    if (file.size === 0) {
      return 'Proof of delivery photo cannot be empty.';
    }

    const dotIndex = file.name.lastIndexOf('.');
    const ext = dotIndex >= 0 ? file.name.slice(dotIndex).toLowerCase() : '';
    if (!ALLOWED_EXTENSIONS.includes(ext)) {
      return 'Only .jpg, .jpeg, .png, and .webp images are allowed.';
    }

    if (file.size > MAX_FILE_SIZE_BYTES) {
      return 'Proof of delivery photo must not exceed 5 MB.';
    }

    return null;
  }

  private revokePreviewUrl(): void {
    const current = this.previewUrl();
    if (current) {
      URL.revokeObjectURL(current);
      this.previewUrl.set(null);
    }
  }
}
