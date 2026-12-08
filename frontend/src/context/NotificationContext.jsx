import React, { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { notificationsApi } from '../api/notifications';
import { getToken } from '../utils/tokenStorage';
import { useToast } from '../components/common/useToast';

const NotificationContext = createContext(null);

const resolveHubUrl = () => {
  const apiUrl = import.meta.env.VITE_API_URL;
  if (apiUrl && /^https?:\/\//i.test(apiUrl)) {
    return `${apiUrl.replace(/\/api\/?$/i, '')}/hubs/notifications`;
  }
  return '/hubs/notifications';
};

export const NotificationProvider = ({ children }) => {
  const [notifications, setNotifications] = useState([]);
  const [isConnected, setIsConnected] = useState(false);
  const { showToast } = useToast();

  const refreshNotifications = useCallback(async () => {
    if (!getToken()) return;
    try {
      const response = await notificationsApi.getNotifications(false, 30);
      if (response?.success && Array.isArray(response.data)) {
        setNotifications(response.data);
      }
    } catch (error) {
      console.error('Failed to load notifications:', error);
    }
  }, []);

  useEffect(() => {
    const token = getToken();
    if (!token) return undefined;

    let isDisposed = false;
    refreshNotifications();

    const connection = new HubConnectionBuilder()
      .withUrl(resolveHubUrl(), {
        accessTokenFactory: () => getToken() || ''
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Information)
      .build();

    connection.on('ReceiveNotification', (notification) => {
      if (isDisposed || !notification) return;

      setNotifications((prev) => {
        if (prev.some((item) => item.id === notification.id)) {
          return prev;
        }
        return [notification, ...prev];
      });

      showToast(`${notification.title}: ${notification.message}`, 'info');
    });

    connection.onreconnecting(() => {
      if (!isDisposed) setIsConnected(false);
    });

    connection.onreconnected(() => {
      if (!isDisposed) {
        setIsConnected(true);
        refreshNotifications();
      }
    });

    connection.onclose(() => {
      if (!isDisposed) setIsConnected(false);
    });

    connection
      .start()
      .then(() => {
        if (!isDisposed) setIsConnected(true);
      })
      .catch((error) => {
        console.error('SignalR connection failed:', error);
      });

    return () => {
      isDisposed = true;
      setIsConnected(false);
      connection.stop().catch(() => {});
    };
  }, [refreshNotifications, showToast]);

  const markAsRead = useCallback(async (id) => {
    setNotifications((prev) =>
      prev.map((item) =>
        item.id === id ? { ...item, isRead: true, readAtUtc: item.readAtUtc || new Date().toISOString() } : item
      )
    );

    try {
      await notificationsApi.markAsRead(id);
    } catch (error) {
      console.error('Failed to mark notification as read:', error);
    }
  }, []);

  const markAllAsRead = useCallback(async () => {
    const now = new Date().toISOString();
    setNotifications((prev) =>
      prev.map((item) => (item.isRead ? item : { ...item, isRead: true, readAtUtc: now }))
    );

    try {
      await notificationsApi.markAllAsRead();
    } catch (error) {
      console.error('Failed to mark all notifications as read:', error);
    }
  }, []);

  const unreadCount = useMemo(
    () => notifications.filter((item) => !item.isRead).length,
    [notifications]
  );

  const value = useMemo(
    () => ({
      notifications,
      unreadCount,
      isConnected,
      markAsRead,
      markAllAsRead,
      refreshNotifications
    }),
    [notifications, unreadCount, isConnected, markAsRead, markAllAsRead, refreshNotifications]
  );

  return <NotificationContext.Provider value={value}>{children}</NotificationContext.Provider>;
};

export const useNotifications = () => {
  const context = useContext(NotificationContext);
  if (!context) {
    return {
      notifications: [],
      unreadCount: 0,
      isConnected: false,
      markAsRead: async () => {},
      markAllAsRead: async () => {},
      refreshNotifications: async () => {}
    };
  }
  return context;
};
