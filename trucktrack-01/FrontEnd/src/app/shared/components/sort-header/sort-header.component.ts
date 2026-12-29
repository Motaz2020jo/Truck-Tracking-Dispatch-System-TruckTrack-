import { Component, computed, input, output } from '@angular/core';

export interface SortToggleEvent {
  sortBy: string;
  sortDescending: boolean;
}

@Component({
  selector: 'app-sort-header',
  standalone: true,
  templateUrl: './sort-header.component.html',
  styleUrl: './sort-header.component.css',
})
export class SortHeaderComponent {
  readonly label = input.required<string>();
  readonly field = input.required<string>();
  readonly activeSortBy = input<string>('');
  readonly activeSortDescending = input<boolean | undefined>(undefined);

  readonly sortToggle = output<SortToggleEvent>();

  readonly isActive = computed(() => this.activeSortBy() === this.field());

  readonly indicator = computed(() => {
    if (!this.isActive()) {
      return '↕';
    }
    return this.activeSortDescending() ? '↓' : '↑';
  });

  onClick(): void {
    const fieldName = this.field();
    if (!fieldName) {
      return;
    }

    const nextDescending = this.isActive() ? !Boolean(this.activeSortDescending()) : false;

    this.sortToggle.emit({
      sortBy: fieldName,
      sortDescending: nextDescending,
    });
  }
}