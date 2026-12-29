import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NotificationService } from '../../../core/services/notification.service';
import { NotificationResponse } from '../../../core/models/notification.model';

@Component({
  selector: 'app-notification-bell',
  standalone: true,
  imports: [CommonModule, DatePipe],
  templateUrl: './notification-bell.component.html',
  styleUrl: './notification-bell.component.css',
  host: {
    '(document:keydown.escape)': 'closeDropdown()',
  },
})
export class NotificationBellComponent implements OnInit {
  readonly notificationService = inject(NotificationService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly isOpen = signal(false);

  ngOnInit(): void {
    this.notificationService
      .loadNotifications()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();

    const token = this.getStoredToken();
    if (token) {
      this.notificationService.startRealtime(token);
    }
  }

  toggleDropdown(): void {
    const nextState = !this.isOpen();
    this.isOpen.set(nextState);
    if (nextState) {
      this.notificationService
        .loadNotifications()
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe();
    }
  }

  closeDropdown(): void {
    this.isOpen.set(false);
  }

  onMarkAllAsRead(): void {
    if (this.notificationService.unreadCount() === 0) return;

    this.notificationService.markAllAsRead().pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  onNotificationClick(item: NotificationResponse): void {
    const navigate = () => {
      this.closeDropdown();
      if (item.link) {
        this.router.navigateByUrl(item.link);
      }
    };

    if (item.isRead) {
      navigate();
      return;
    }

    this.notificationService
      .markAsRead(item.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: navigate,
        error: navigate,
      });
  }

  private getStoredToken(): string | null {
    return (
      localStorage.getItem('trucktrack_token') ??
      localStorage.getItem('access_token') ??
      localStorage.getItem('token') ??
      sessionStorage.getItem('trucktrack_token') ??
      sessionStorage.getItem('access_token') ??
      sessionStorage.getItem('token')
    );
  }
}
