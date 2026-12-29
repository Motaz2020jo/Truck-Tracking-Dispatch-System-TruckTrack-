export interface NotificationResponse {
  id: number;
  title: string;
  message: string;
  link?: string | null;
  isRead: boolean;
  createdAt: string;
}

export interface NotificationListResponse {
  unreadCount: number;
  items: NotificationResponse[];
}

export interface RealtimeTripNotificationUpdate {
  tripId: number;
  link?: string | null;
  title: string;
  receivedAt: string;
}
