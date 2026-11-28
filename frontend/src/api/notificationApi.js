import axiosClient from './axiosClient';

export const notificationApi = {
  // Lấy 20 thông báo mới nhất kèm số lượng chưa đọc của người dùng hiện tại
  getMyNotifications: () => axiosClient.get('/notifications/me'),

  // Đánh dấu 1 thông báo đã đọc
  markAsRead: (id) => axiosClient.patch(`/notifications/${id}/read`),

  // Đánh dấu tất cả thông báo đã đọc
  markAllAsRead: () => axiosClient.patch('/notifications/read-all'),
};
