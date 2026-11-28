import React from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { ShieldAlert, ArrowLeft, Home } from 'lucide-react';

export const Forbidden = () => {
  const { role } = useAuth();

  const getHomeRoute = () => {
    const r = (role || '').toLowerCase();
    if (r === 'admin' || r === 'hr') return '/admin/dashboard';
    if (r === 'manager') return '/manager/pending-approvals';
    return '/employee/dashboard';
  };

  return (
    <div className="min-h-[70vh] flex flex-col items-center justify-center text-center p-6">
      <div className="w-20 h-20 bg-rose-50 text-rose-600 rounded-3xl flex items-center justify-center mb-6 shadow-sm border border-rose-100">
        <ShieldAlert className="w-10 h-10" />
      </div>
      <h1 className="text-3xl font-extrabold text-slate-800 mb-2 tracking-tight">403 - Không có quyền truy cập</h1>
      <p className="text-slate-500 max-w-md mb-8 text-sm leading-relaxed">
        Tài khoản của bạn ({role || 'Người dùng'}) không có quyền xem hoặc thao tác trên trang này. Vui lòng liên hệ Quản trị viên (HR/Admin) nếu bạn cần phân quyền bổ sung.
      </p>
      <div className="flex items-center gap-3">
        <Link
          to={getHomeRoute()}
          className="inline-flex items-center gap-2 px-5 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-xs transition-all cursor-pointer"
        >
          <Home className="w-4 h-4" />
          Về trang làm việc chính
        </Link>
      </div>
    </div>
  );
};

export default Forbidden;
