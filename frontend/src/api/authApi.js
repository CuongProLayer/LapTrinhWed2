import axiosClient from './axiosClient';

export const authApi = {
  login: (data) => axiosClient.post('/auth/login', data),
  register: (data) => axiosClient.post('/auth/register', data),
  refreshToken: (data) => axiosClient.post('/auth/refresh-token', data),
  revokeToken: (data) => axiosClient.post('/auth/revoke-token', data),
  changePassword: (data) => axiosClient.post('/auth/change-password', data),
  getProfile: (id) => axiosClient.get(`/users/${id}`),
};
