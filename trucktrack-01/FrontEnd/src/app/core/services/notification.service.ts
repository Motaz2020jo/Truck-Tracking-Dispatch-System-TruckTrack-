import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import * as signalR from '@microsoft/signalr';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  NotificationListResponse,
  NotificationResponse,
  RealtimeTripNotificationUpdate,
} from '../models/notification.model';

@Injectable({
  providedIn: 'root',
})
export class NotificationService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/notifications`;
  private readonly hubUrl = `${environment.apiUrl.replace(/\/api\/?$/, '')}/hubs/notifications`;

  private hubConnection: signalR.HubConnection | null = null;
  private activeToken: string | null = null;

  readonly notifications = signal<NotificationResponse[]>([]);
  readonly unreadCount = signal<number>(0);
  readonly isLoading = signal<boolean>(false);
  readonly hasUnread = computed(() => this.unreadCount() > 0);
  readonly latestTripUpdate = signal<RealtimeTripNotificationUpdate | null>(null);

  loadNotifications(): Observable<NotificationListResponse> {
    this.isLoading.set(true);
    return this.http.get<NotificationListResponse>(this.apiUrl).pipe(
      tap({
        next: (res) => {
          this.notifications.set(res.items ?? []);
          this.unreadCount.set(res.unreadCount ?? 0);
          this.isLoading.set(false);
        },
        error: () => this.isLoading.set(false),
      }),
    );
  }

  loadUnreadCount(): Observable<{ unreadCount: number }> {
    return this.http
      .get<{ unreadCount: number }>(`${this.apiUrl}/unread-count`)
      .pipe(tap((res) => this.unreadCount.set(res.unreadCount ?? 0)));
  }

  markAsRead(id: number): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/${id}/read`, {}).pipe(
      tap(() => {
        let wasUnread = false;
        this.notifications.update((list) =>
          list.map((n) => {
            if (n.id === id) {
              wasUnread = !n.isRead;
              return { ...n, isRead: true };
            }
            return n;
          }),
        );
        if (wasUnread) {
          this.unreadCount.update((c) => Math.max(0, c - 1));
        }
      }),
    );
  }

  markAllAsRead(): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/read-all`, {}).pipe(
      tap(() => {
        this.notifications.update((list) => list.map((n) => ({ ...n, isRead: true })));
        this.unreadCount.set(0);
      }),
    );
  }

  startRealtime(token: string): void {
    if (!token) return;
    if (this.hubConnection && this.activeToken === token) return;

    this.stopRealtime();
    this.activeToken = token;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(this.hubUrl, {
        accessTokenFactory: () => token,
      })
      .withAutomaticReconnect()
      .build();

    connection.on(
      'NotificationReceived',
      (payload: { notification: NotificationResponse; unreadCount: number }) => {
        const notification = payload?.notification;
        if (!notification) return;

        this.notifications.update((list) => {
          const deduped = list.filter((item) => item.id !== notification.id);
          return [notification, ...deduped].slice(0, 50);
        });

        if (typeof payload.unreadCount === 'number') {
          this.unreadCount.set(payload.unreadCount);
        }

        const tripId = this.extractTripId(notification.link);
        if (tripId !== null) {
          this.latestTripUpdate.set({
            tripId,
            link: notification.link,
            title: notification.title,
            receivedAt: new Date().toISOString(),
          });
        }
      },
    );

    this.hubConnection = connection;

    connection.start().catch((err) => {
      console.warn('Notification hub connection failed:', err);
    });
  }

  stopRealtime(): void {
    const connection = this.hubConnection;
    this.hubConnection = null;
    this.activeToken = null;
    if (!connection) return;
    connection.stop().catch(() => {});
  }

  clearState(): void {
    this.notifications.set([]);
    this.unreadCount.set(0);
    this.isLoading.set(false);
    this.latestTripUpdate.set(null);
  }

  private extractTripId(link?: string | null): number | null {
    if (!link) return null;
    const match = /\/trips\/(\d+)(?:[/?#]|$)/.exec(link);
    return match ? Number(match[1]) : null;
  }
}
