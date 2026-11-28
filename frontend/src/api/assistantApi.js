import axiosClient from './axiosClient';

export const assistantApi = {
  chat: (data) => axiosClient.post('/assistant/chat', data),
};
