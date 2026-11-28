import axiosClient from './axiosClient';

export const leaveApi = {
  // Tính ngày nghỉ thực tế (loại T7, CN & Lễ)
  calculateDays: (data) => axiosClient.post('/leave-requests/calculate-days', data),

  // Lấy danh sách đơn nghỉ kèm phân trang và lọc
  getRequests: (params) => axiosClient.get('/leave-requests', { params }),

  // Chi tiết đơn
  getRequestById: (id) => axiosClient.get(`/leave-requests/${id}`),

  // Tạo đơn mới
  createRequest: (data) => axiosClient.post('/leave-requests', data),

  // Upload file minh chứng
  uploadAttachment: (file) => {
    const formData = new FormData();
    formData.append('file', file);
    return axiosClient.post('/leave-requests/upload-attachment', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
  },

  // Duyệt đơn
  approveRequest: (id, reviewNote) => axiosClient.post(`/leave-requests/${id}/approve`, { reviewNote }),

  // Từ chối đơn
  rejectRequest: (id, reviewNote) => axiosClient.post(`/leave-requests/${id}/reject`, { reviewNote }),

  // Nhân viên hủy đơn
  cancelRequest: (id) => axiosClient.post(`/leave-requests/${id}/cancel`),

  // Tóm tắt quỹ phép của nhân viên
  getEmployeeSummary: (userId) => axiosClient.get(`/leave-requests/employee-summary/${userId}`),

  // Danh mục loại phép
  getLeaveTypes: () => axiosClient.get('/leave-types'),

  // Quỹ phép
  getLeaveBalances: (params) => axiosClient.get('/leave-balances', { params }),
};
