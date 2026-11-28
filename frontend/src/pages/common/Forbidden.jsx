import React from 'react';
import { Link } from 'react-router-dom';
import { ShieldAlert, ArrowLeft } from 'lucide-react';

export const Forbidden = () => {
  return (
    <div className="min-h-[70vh] flex flex-col items-center justify-center text-center p-6">
      <div className="w-20 h-20 bg-rose-50 text-rose-600 rounded-3xl flex items-center justify-center mb-6 shadow-sm border border-rose-100">
        <ShieldAlert className="w-10 h-10" />
      </div>
      <h1 className="text-3xl font-bold text-slate-800 mb-2">403 - Không có quyền truy cập</h1>
      <p className="text-slate-500 max-w-md mb-8">
        Bạn không có quyền xem trang này. Vui lòng liên hệ Quản trị viên (HR/Admin) nếu bạn cần cấp quyền.
      </p>
      <Link
        to="/"
        className="inline-flex items-center gap-2 px-5 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-medium rounded-xl shadow-xs transition-all"
      >
        <ArrowLeft className="w-4 h-4" />
        Về trang chính
      </Link>
    </div>
  );
};
