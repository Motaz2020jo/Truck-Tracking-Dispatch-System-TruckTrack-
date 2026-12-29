import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuditLogItem, AuditLogQuery } from '../../core/models/audit-log.model';
import { AuditLogsService } from '../../core/services/audit-logs.service';
import { PaginationBarComponent } from '../../shared/components/pagination-bar/pagination-bar.component';

@Component({
  selector: 'app-audit-logs',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PaginationBarComponent],
  templateUrl: './audit-logs.component.html',
  styleUrl: './audit-logs.component.css',
})
export class AuditLogsComponent implements OnInit {
  private readonly auditLogsService = inject(AuditLogsService);
  private readonly fb = inject(FormBuilder);

  readonly logs = signal<AuditLogItem[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly pageNumber = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);
  readonly hasPreviousPage = signal(false);
  readonly hasNextPage = signal(false);

  readonly selectedLog = signal<AuditLogItem | null>(null);

  readonly filterForm = this.fb.group({
    userId: [''],
    action: [''],
    fromDate: [''],
    toDate: [''],
  });

  readonly rangeText = computed(() => {
    const total = this.totalCount();
    if (total === 0) return '0 of 0';
    const start = (this.pageNumber() - 1) * this.pageSize() + 1;
    const end = Math.min(start + this.logs().length - 1, total);
    return `${start}–${end} of ${total}`;
  });

  ngOnInit(): void {
    this.loadLogs(1);
  }

  applyFilters(): void {
    const raw = this.filterForm.getRawValue();
    const fromDate = this.normalizeText(raw.fromDate);
    const toDate = this.normalizeText(raw.toDate);

    if (fromDate && toDate && fromDate > toDate) {
      this.errorMessage.set('From Date must be earlier than or equal to To Date.');
      return;
    }

    this.errorMessage.set(null);
    this.loadLogs(1);
  }

  resetFilters(): void {
    this.filterForm.reset({
      userId: '',
      action: '',
      fromDate: '',
      toDate: '',
    });
    this.errorMessage.set(null);
    this.loadLogs(1);
  }

  onPageSizeChange(newSize: number): void {
    if (!Number.isNaN(newSize) && newSize > 0 && newSize !== this.pageSize()) {
      this.pageSize.set(newSize);
      this.loadLogs(1);
    }
  }

  goToPage(page: number): void {
    if (page < 1) return;
    if (this.totalPages() > 0 && page > this.totalPages()) return;
    this.loadLogs(page);
  }

  openDetails(log: AuditLogItem): void {
    this.selectedLog.set(log);
  }

  closeDetails(): void {
    this.selectedLog.set(null);
  }

  actionBadgeClass(action: string): string {
    const normalized = action.toLowerCase();
    if (normalized.includes('delete') || normalized.includes('deactivat') || normalized.includes('cancel')) {
      return 'bg-danger-subtle text-danger border border-danger-subtle';
    }
    if (normalized.includes('role') || normalized.includes('update') || normalized.includes('assign')) {
      return 'bg-warning-subtle text-dark border border-warning-subtle';
    }
    if (normalized.includes('create') || normalized.includes('resolv')) {
      return 'bg-success-subtle text-success border border-success-subtle';
    }
    return 'bg-secondary-subtle text-dark border border-secondary-subtle';
  }

  private normalizeText(value: unknown): string {
    if (value == null) return '';
    return String(value).trim();
  }

  private loadLogs(page: number): void {
    const raw = this.filterForm.getRawValue();
    const userIdStr = this.normalizeText(raw.userId);
    const userIdNum = userIdStr && /^\d+$/.test(userIdStr) ? Number(userIdStr) : null;
    const actionStr = this.normalizeText(raw.action);
    const fromDateStr = this.normalizeText(raw.fromDate);
    const toDateStr = this.normalizeText(raw.toDate);

    const query: AuditLogQuery = {
      userId: userIdNum != null && !Number.isNaN(userIdNum) ? userIdNum : null,
      action: actionStr || null,
      fromDate: fromDateStr || null,
      toDate: toDateStr || null,
      page,
      pageSize: this.pageSize(),
    };

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.auditLogsService
      .getAuditLogs(query)
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (res) => {
          this.logs.set(res.items ?? []);
          this.pageNumber.set(res.pageNumber ?? page);
          this.pageSize.set(res.pageSize ?? this.pageSize());
          this.totalCount.set(res.totalCount ?? 0);
          this.totalPages.set(res.totalPages ?? 0);
          this.hasPreviousPage.set(Boolean(res.hasPreviousPage));
          this.hasNextPage.set(Boolean(res.hasNextPage));
        },
        error: (err) => {
          const msg =
            err?.error?.message ||
            (err?.status === 403 ? 'Access denied. Admins only.' : 'Failed to load audit logs.');
          this.errorMessage.set(msg);
          this.logs.set([]);
        },
      });
  }
}