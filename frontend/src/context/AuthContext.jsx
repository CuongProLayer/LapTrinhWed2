import React, { createContext, useContext, useState, useEffect } from 'react';
import { authApi } from '../api/authApi';
import { signalRService } from '../services/signalRService';
import toast from 'react-hot-toast';

const AuthContext = createContext(null);

export const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(() => {
    try {
      const savedUser = localStorage.getItem('user');
      if (!savedUser || savedUser === 'undefined' || savedUser === 'null') return null;
      return JSON.parse(savedUser);
    } catch (e) {
      console.warn('Lỗi phân tích user từ localStorage, đang xóa cache:', e);
      try {
        localStorage.removeItem('user');
      } catch {}
      return null;
    }
  });

  const [token, setToken] = useState(() => {
    try {
      const savedToken = localStorage.getItem('token');
      return savedToken && savedToken !== 'undefined' && savedToken !== 'null' ? savedToken : null;
    } catch {
      return null;
    }
  });

  const [refreshToken, setRefreshToken] = useState(() => {
    try {
      const savedRef = localStorage.getItem('refreshToken');
      return savedRef && savedRef !== 'undefined' && savedRef !== 'null' ? savedRef : null;
    } catch {
      return null;
    }
  });

  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (token) {
      signalRService.startConnection(token);
    } else {
      signalRService.stopConnection();
    }
  }, [token]);

  const login = async (email, password) => {
    try {
      const response = await authApi.login({ email, password });
      const authData = response.data || response;

      const accessToken = authData.token;
      const refToken = authData.refreshToken;
      const userData = authData.user;

      setToken(accessToken);
      setRefreshToken(refToken);
      setUser(userData);

      localStorage.setItem('token', accessToken);
      if (refToken) localStorage.setItem('refreshToken', refToken);
      localStorage.setItem('user', JSON.stringify(userData));

      signalRService.startConnection(accessToken);
      toast.success(`Xin chào ${userData.fullName}!`);
      return userData;
    } catch (err) {
      const errorMsg = err.response?.data?.message || err.response?.data?.errors?.[0] || 'Đăng nhập không thành công.';
      toast.error(errorMsg);
      throw err;
    }
  };

  const logout = async () => {
    try {
      if (refreshToken) {
        await authApi.revokeToken({ refreshToken });
      }
    } catch (e) {
      // Ignore revoke errors on logout
    } finally {
      signalRService.stopConnection();
      setUser(null);
      setToken(null);
      setRefreshToken(null);
      localStorage.clear();
      toast.success('Đã đăng xuất.');
    }
  };

  const isRole = (...roles) => {
    if (!user || !user.role) return false;
    const userRole = user.role.toLowerCase();
    return roles.some((r) => r.toLowerCase() === userRole);
  };

  const updateMustChangePassword = (val) => {
    setUser((prev) => {
      if (!prev) return prev;
      const updated = { ...prev, mustChangePassword: val };
      localStorage.setItem('user', JSON.stringify(updated));
      return updated;
    });
  };

  const value = {
    user,
    token,
    refreshToken,
    loading,
    isAuthenticated: !!token && !!user,
    role: user?.role || '',
    isRole,
    login,
    logout,
    updateMustChangePassword,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
