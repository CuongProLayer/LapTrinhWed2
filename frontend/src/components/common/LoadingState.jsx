import React from 'react';
import { Loader2 } from 'lucide-react';

export const LoadingState = ({ message = 'Đang tải dữ liệu...', height = 'py-16' }) => {
  return (
    <div className={`flex flex-col items-center justify-center text-center ${height} text-slate-500`}>
      <div className="w-10 h-10 rounded-2xl bg-blue-50 border border-blue-100 flex items-center justify-center text-blue-600 mb-3 shadow-xs">
        <Loader2 className="w-5 h-5 animate-spin" />
      </div>
      <p className="text-sm font-medium text-slate-600">{message}</p>
    </div>
  );
};

export default LoadingState;
