import axiosClient from './axiosClient';

export const notificationsApi = {
  getNotifications: (unreadOnly = false, take = 30) =>
    axiosClient.get(`/notifications?unreadOnly=${unreadOnly}&take=${take}`),

  getUnreadCount: () => axiosClient.get('/notifications/unread-count'),

  markAsRead: (id) => axiosClient.patch(`/notifications/${id}/read`),

  markAllAsRead: () => axiosClient.patch('/notifications/read-all')
};
