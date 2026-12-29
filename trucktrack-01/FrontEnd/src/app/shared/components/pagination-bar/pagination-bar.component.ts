
import { Component, computed, input, output } from '@angular/core';


@Component({

  selector: 'app-pagination-bar',
  standalone: true,
  templateUrl: './pagination-bar.component.html',
  styleUrl: './pagination-bar.component.css',
})
export class PaginationBarComponent {
  readonly pageNumber = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly totalPages = input<number>(1);
  readonly hasPreviousPage = input<boolean>(false);
  readonly hasNextPage = input<boolean>(false);
  readonly isLoading = input<boolean>(false);
  readonly pageSizes = input<number[]>([10, 20, 50]);
  readonly itemLabel = input<string>('items');

  readonly pageChange = output<number>();
  readonly pageSizeChange = output<number>();

  readonly resolvedTotalPages = computed(() => {
    if (this.totalPages() > 0) {
      return this.totalPages();
    }
    return Math.max(1, Math.ceil(this.totalCount() / Math.max(1, this.pageSize())));
  });

  readonly startItem = computed(() => {
    if (this.totalCount() === 0) return 0;
    return (this.pageNumber() - 1) * this.pageSize() + 1;
  });

  readonly endItem = computed(() =>
    Math.min(this.totalCount(), this.pageNumber() * this.pageSize()),
  );

  readonly pageNumbers = computed(() => {
    const total = this.resolvedTotalPages();
    const current = this.pageNumber();
    const delta = 2;
    const start = Math.max(1, current - delta);
    const end = Math.min(total, current + delta);
    const pages: number[] = [];

    for (let i = start; i <= end; i++) {
      pages.push(i);
    }

    return pages;
  });

  goToPage(page: number): void {
    if (
      this.isLoading() ||
      page < 1 ||
      page > this.resolvedTotalPages() ||
      page === this.pageNumber()
    ) {
      return;
    }
    this.pageChange.emit(page);
  }

  goToPreviousPage(): void {
    if (this.hasPreviousPage() && !this.isLoading()) {
      this.goToPage(this.pageNumber() - 1);
    }
  }

  goToNextPage(): void {
    if (this.hasNextPage() && !this.isLoading()) {
      this.goToPage(this.pageNumber() + 1);
    }
  }

  onPageSizeSelect(rawValue: string): void {
    const nextSize = Number(rawValue);
    if (!Number.isNaN(nextSize) && nextSize > 0 && nextSize !== this.pageSize()) {
      this.pageSizeChange.emit(nextSize);
    }
  }
}