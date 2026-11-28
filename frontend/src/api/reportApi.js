import axiosClient from './axiosClient';

export const reportApi = {
  getDashboardStats: (year) => axiosClient.get('/reports/dashboard', { params: { year } }),

  exportExcel: async (year, month, departmentId) => {
    const token = localStorage.getItem('token');
    const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5136/api';

    const params = new URLSearchParams();
    if (year) params.append('year', year);
    if (month) params.append('month', month);
    if (departmentId) params.append('departmentId', departmentId);

    const url = `${API_BASE_URL}/reports/export-excel?${params.toString()}`;
    const response = await fetch(url, {
      headers: {
        Authorization: `Bearer ${token}`,
      },
    });

    if (!response.ok) {
      throw new Error('Lỗi khi tải file Excel báo cáo');
    }

    const blob = await response.blob();
    const downloadUrl = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = downloadUrl;
    a.download = `BaoCao_NghiPhep_${year || new Date().getFullYear()}.xlsx`;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(downloadUrl);
    document.body.removeChild(a);
  },
};

export const adminApi = {
  // Users
  getUsers: (params) => axiosClient.get('/users', { params }),
  getUserById: (id) => axiosClient.get(`/users/${id}`),
  createUser: (data) => axiosClient.post('/users', data),
  updateUser: (id, data) => axiosClient.put(`/users/${id}`, data),
  deleteUser: (id) => axiosClient.delete(`/users/${id}`),
  restoreUser: (id) => axiosClient.patch(`/users/${id}/restore`),
  resetPassword: (id, data) => axiosClient.post(`/users/${id}/reset-password`, data),

  // Departments
  getDepartments: (params) => axiosClient.get('/departments', { params }),
  getDepartmentById: (id) => axiosClient.get(`/departments/${id}`),
  createDepartment: (data) => axiosClient.post('/departments', data),
  updateDepartment: (id, data) => axiosClient.put(`/departments/${id}`, data),
  deleteDepartment: (id) => axiosClient.delete(`/departments/${id}`),
  restoreDepartment: (id) => axiosClient.patch(`/departments/${id}/restore`),

  // LeaveTypes
  getLeaveTypes: () => axiosClient.get('/leave-types'),
  createLeaveType: (data) => axiosClient.post('/leave-types', data),
  updateLeaveType: (id, data) => axiosClient.put(`/leave-types/${id}`, data),
  deleteLeaveType: (id) => axiosClient.delete(`/leave-types/${id}`),

  // Holidays
  getHolidays: (params) => axiosClient.get('/holidays', { params }),
  createHoliday: (data) => axiosClient.post('/holidays', data),
  updateHoliday: (id, data) => axiosClient.put(`/holidays/${id}`, data),
  deleteHoliday: (id) => axiosClient.delete(`/holidays/${id}`),

  // Leave Balances
  initializeYear: (year) => axiosClient.post('/leave-balances/initialize-year', { year }),

  // Notifications
  getNotifications: () => axiosClient.get('/notifications'),
  markAsRead: (id) => axiosClient.patch(`/notifications/${id}/read`),

  // Audit Logs
  getAuditLogs: (params) => axiosClient.get('/audit-logs', { params }),
};
