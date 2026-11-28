import React from 'react';

const statusConfig = {
  approved: {
    label: 'Đã duyệt',
    className: 'bg-emerald-50 text-emerald-700 border-emerald-200 ring-emerald-600/20',
    dot: 'bg-emerald-500',
  },
  pending: {
    label: 'Chờ duyệt',
    className: 'bg-amber-50 text-amber-700 border-amber-200 ring-amber-600/20',
    dot: 'bg-amber-500 animate-pulse',
  },
  rejected: {
    label: 'Từ chối',
    className: 'bg-rose-50 text-rose-700 border-rose-200 ring-rose-600/20',
    dot: 'bg-rose-500',
  },
  cancelled: {
    label: 'Đã hủy',
    className: 'bg-slate-100 text-slate-600 border-slate-200 ring-slate-600/20',
    dot: 'bg-slate-400',
  },
};

export const Badge = ({ status, className = '' }) => {
  const key = (status || '').toLowerCase();
  const config = statusConfig[key] || {
    label: status,
    className: 'bg-gray-100 text-gray-700 border-gray-200 ring-gray-600/20',
    dot: 'bg-gray-400',
  };

  return (
    <span
      className={`inline-flex items-center gap-1.5 px-2.5 py-1 text-xs font-medium rounded-full border ring-1 ring-inset ${config.className} ${className}`}
    >
      <span className={`w-1.5 h-1.5 rounded-full ${config.dot}`} />
      {config.label}
    </span>
  );
};
