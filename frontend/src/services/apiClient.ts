import axios from 'axios';
import { useAuthStore } from '../store/useAuthStore';

const baseURL =
  import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5242/api/v1';

export const apiClient = axios.create({
  baseURL,
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json',
  },
});

apiClient.interceptors.request.use((config) => {
  const token = useAuthStore.getState().accessToken;
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});
