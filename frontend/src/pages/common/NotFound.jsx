import React from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { FileQuestion, ArrowLeft, Home } from 'lucide-react';

export const NotFound = () => {
  const { role, isAuthenticated } = useAuth();

  const getHomeRoute = () => {
    if (!isAuthenticated) return '/login';
    const r = (role || '').toLowerCase();
    if (r === 'admin' || r === 'hr') return '/admin/dashboard';
    if (r === 'manager') return '/manager/pending-approvals';
    return '/employee/dashboard';
  };

  return (
    <div className="min-h-screen flex flex-col items-center justify-center text-center p-6 bg-slate-50">
      <div className="w-20 h-20 bg-blue-50 text-blue-600 rounded-3xl flex items-center justify-center mb-6 shadow-sm border border-blue-100">
        <FileQuestion className="w-10 h-10" />
      </div>
      <h1 className="text-4xl font-extrabold text-slate-800 mb-2 tracking-tight">404</h1>
      <p className="text-xl font-bold text-slate-700 mb-2">Trang không tồn tại</p>
      <p className="text-slate-500 max-w-md mb-8 text-sm leading-relaxed">
        Đường dẫn bạn yêu cầu không tồn tại trên hệ thống hoặc đã được điều chuyển.
      </p>
      <Link
        to={getHomeRoute()}
        className="inline-flex items-center gap-2 px-6 py-3 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-xs transition-all cursor-pointer"
      >
        <Home className="w-4 h-4" />
        {isAuthenticated ? 'Quay lại trang chính' : 'Đến trang đăng nhập'}
      </Link>
    </div>
  );
};

export default NotFound;
