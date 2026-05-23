import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000/api';

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor to add token
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor for error handling
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

// Auth API
export const authApi = {
  login: async (username: string, password: string) => {
    const response = await api.post('/auth/login', { username, password });
    return response.data;
  },
  register: async (username: string, email: string, password: string) => {
    const response = await api.post('/auth/register', { username, email, password });
    return response.data;
  },
  getMe: async () => {
    const response = await api.get('/auth/me');
    return response.data;
  },
};

// Facebook API
export const facebookApi = {
  getPosts: async (limit: number = 10) => {
    const response = await api.get(`/facebook/posts?limit=${limit}`);
    return response.data;
  },
  getPostById: async (postId: string) => {
    const response = await api.get(`/facebook/posts/${postId}`);
    return response.data;
  },
  createPost: async (message: string, link?: string) => {
    const response = await api.post('/facebook/posts', { message, link });
    return response.data;
  },
  getComments: async (postId: string, limit: number = 50) => {
    const response = await api.get(`/facebook/posts/${postId}/comments?limit=${limit}`);
    return response.data;
  },
  hideComment: async (commentId: string) => {
    const response = await api.post(`/facebook/comments/${commentId}/hide`);
    return response.data;
  },
  replyToComment: async (commentId: string, message: string) => {
    const response = await api.post(`/facebook/comments/${commentId}/reply`, { message });
    return response.data;
  },
};

export default api;
