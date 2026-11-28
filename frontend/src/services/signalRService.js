import * as signalR from '@microsoft/signalr';

class SignalRService {
  constructor() {
    this.connection = null;
    this.listeners = [];
  }

  async startConnection(token) {
    if (this.connection && this.connection.state === signalR.HubConnectionState.Connected) {
      return;
    }

    const HUB_URL = import.meta.env.VITE_HUB_URL || 'http://localhost:5136/hubs/notifications';

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL, {
        accessTokenFactory: () => token || localStorage.getItem('token') || '',
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    this.connection.on('ReceiveNotification', (notification) => {
      this.listeners.forEach((callback) => callback(notification));
    });

    try {
      await this.connection.start();
      console.log('SignalR connected to NotificationHub.');
    } catch (err) {
      console.warn('SignalR Connection Error:', err);
    }
  }

  stopConnection() {
    if (this.connection) {
      this.connection.stop();
      this.connection = null;
    }
  }

  onNotificationReceived(callback) {
    this.listeners.push(callback);
    return () => {
      this.listeners = this.listeners.filter((cb) => cb !== callback);
    };
  }
}

export const signalRService = new SignalRService();
