import React, { useState, useEffect } from 'react';
import { Calendar } from 'lucide-react';
import { leaveApi } from '../../api/leaveApi';

export const YearSelector = ({
  selectedYear,
  onChange,
  showAllOption = false,
  allLabel = 'Tất cả các năm',
  className = '',
  disabled = false,
}) => {
  const currentYear = new Date().getFullYear();
  const [years, setYears] = useState([currentYear + 1, currentYear, currentYear - 1]);
  const [loading, setLoading] = useState(false);

  const fetchYears = async () => {
    setLoading(true);
    try {
      const res = await leaveApi.getAvailableYears();
      const list = res.data || res || [];
      if (Array.isArray(list) && list.length > 0) {
        setYears(list);
      }
    } catch (err) {
      // Fallback
      setYears([currentYear + 1, currentYear, currentYear - 1]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchYears();

    const handleUpdate = () => fetchYears();
    window.addEventListener('available-years-updated', handleUpdate);
    return () => window.removeEventListener('available-years-updated', handleUpdate);
  }, []);

  return (
    <div className={`relative inline-flex items-center ${className}`}>
      <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none text-slate-400">
        <Calendar className="w-4 h-4" />
      </div>
      <select
        value={selectedYear ?? ''}
        onChange={(e) => {
          const val = e.target.value;
          onChange(val === '' ? '' : Number(val));
        }}
        disabled={disabled || loading}
        className="pl-9 pr-8 py-2 bg-white border border-slate-200 hover:border-slate-300 rounded-xl text-sm font-semibold text-slate-700 shadow-xs focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500 transition-all cursor-pointer disabled:opacity-60 disabled:cursor-not-allowed appearance-none"
      >
        {showAllOption && <option value="">{allLabel}</option>}
        {years.map((y) => (
          <option key={y} value={y}>
            Năm {y}
          </option>
        ))}
      </select>
      <div className="absolute inset-y-0 right-0 pr-2.5 flex items-center pointer-events-none text-slate-400">
        <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M19 9l-7 7-7-7" />
        </svg>
      </div>
    </div>
  );
};
