import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { leaveApi } from '../../api/leaveApi';
import { Badge } from '../../components/common/Badge';
import { Skeleton } from '../../components/common/LoadingSkeleton';
import { YearSelector } from '../../components/common/YearSelector';
import { EmptyState } from '../../components/common/EmptyState';
import { formatDate } from '../../utils/formatDate';
import { CalendarPlus, CalendarCheck, Clock, CheckCircle2, History, AlertCircle } from 'lucide-react';
import toast from 'react-hot-toast';

export const EmployeeDashboard = () => {
  const { user } = useAuth();
  const [selectedYear, setSelectedYear] = useState(new Date().getFullYear());
  const [summary, setSummary] = useState(null);
  const [recentRequests, setRecentRequests] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchDashboardData(selectedYear);
  }, [user, selectedYear]);

  const fetchDashboardData = async (year = selectedYear) => {
    if (!user?.id) return;
    setLoading(true);
    try {
      const [sumRes, reqRes] = await Promise.all([
        leaveApi.getEmployeeSummary(user.id, year),
        leaveApi.getRequests({ userId: user.id, year, pageNumber: 1, pageSize: 5 }),
      ]);

      setSummary(sumRes.data || sumRes);
      setRecentRequests(reqRes.items || reqRes.data || []);
    } catch (err) {
      toast.error('Không thể tải thông tin quỹ phép.');
    } finally {
      setLoading(false);
    }
  };

  const stats = summary?.stats || {};
  const isInitialized = summary?.isInitialized ?? stats.isInitialized ?? true;
  const currentYear = selectedYear;

  return (
    <div className="space-y-8">
      {/* Welcome Banner */}
      <div className="bg-gradient-to-r from-blue-600 to-indigo-700 rounded-3xl p-6 sm:p-8 text-white shadow-xl shadow-blue-500/10 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-6">
        <div>
          <span className="px-3 py-1 bg-white/20 backdrop-blur-md rounded-full text-xs font-semibold uppercase tracking-wider">
            Năm làm việc {currentYear}
          </span>
          <h1 className="text-2xl sm:text-3xl font-extrabold mt-3 tracking-tight">
            Xin chào, {user?.fullName}!
          </h1>
          <p className="text-blue-100 text-sm mt-1 max-w-xl">
            Phòng ban: <strong className="text-white">{user?.department || 'Chung'}</strong> | Mã NV: <strong className="text-white">NV{657912330 + (user?.id || 0)}</strong>
          </p>
        </div>

        <Link
          to="/employee/create-request"
          className="inline-flex items-center gap-2 px-5 py-3 bg-white text-blue-700 hover:bg-blue-50 font-bold rounded-2xl shadow-lg transition-all shrink-0 cursor-pointer text-sm"
        >
          <CalendarPlus className="w-4 h-4 text-blue-600" />
          Tạo đơn xin nghỉ
        </Link>
      </div>

      {/* Quỹ phép duy nhất 12 ngày/năm */}
      <div>
        <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 mb-4">
          <div className="flex items-center gap-3">
            <h2 className="text-lg font-bold text-slate-800 tracking-tight">
              Quỹ ngày nghỉ năm {currentYear} (Hạn mức 12 ngày/năm)
            </h2>
            <span className="text-xs font-semibold px-3 py-1 bg-blue-50 text-blue-700 rounded-full border border-blue-100 hidden sm:inline-block">
              Quỹ chung duy nhất
            </span>
          </div>
          <div className="flex items-center gap-2">
            <span className="text-xs text-slate-400 font-medium">Lọc theo năm:</span>
            <YearSelector selectedYear={selectedYear} onChange={setSelectedYear} />
          </div>
        </div>

        {!isInitialized && !loading && (
          <div className="mb-4 p-4 bg-amber-50 border border-amber-200 rounded-2xl flex items-center gap-3 text-amber-800 text-sm">
            <AlertCircle className="w-5 h-5 text-amber-600 shrink-0" />
            <p>
              Quỹ ngày nghỉ năm <strong>{currentYear}</strong> chưa được khởi tạo. Vui lòng liên hệ HR/Admin để được cấp hạn mức 12 ngày nghỉ cho năm này.
            </p>
          </div>
        )}

        {loading ? (
          <Skeleton className="h-44 rounded-3xl" />
        ) : (
          <div className="bg-white rounded-3xl p-6 sm:p-8 border border-slate-100 shadow-xs hover:shadow-md transition-all space-y-6">
            <div className="flex flex-col lg:flex-row lg:items-center lg:justify-between gap-6">
              {/* Highlight Số ngày còn lại */}
              <div className="flex items-center gap-5">
                <div className="w-16 h-16 rounded-3xl bg-gradient-to-br from-blue-600 to-indigo-600 text-white flex flex-col items-center justify-center font-black shadow-lg shadow-blue-500/20 shrink-0">
                  <span className="text-2xl leading-none">{stats.annualRemaining ?? 12}</span>
                  <span className="text-[10px] uppercase tracking-wider font-semibold opacity-90 mt-0.5">Ngày</span>
                </div>
                <div>
                  <p className="text-xs font-bold uppercase tracking-wider text-slate-400">Số ngày nghỉ còn lại</p>
                  <p className="text-xl sm:text-2xl font-black text-slate-800 tracking-tight mt-0.5">
                    {stats.annualRemaining ?? 12} <span className="text-sm font-semibold text-slate-400">/ 12 ngày làm việc</span>
                  </p>
                  <p className="text-xs text-slate-500 mt-0.5">
                    Áp dụng chung cho toàn bộ các lý do xin nghỉ trong năm
                  </p>
                </div>
              </div>

              {/* 3 chỉ số chi tiết */}
              <div className="grid grid-cols-3 gap-3 sm:gap-6 bg-slate-50/80 p-4 rounded-2xl border border-slate-100/80">
                <div className="text-center sm:text-left">
                  <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400 block">Tổng cấp</span>
                  <span className="text-lg sm:text-xl font-black text-slate-800 mt-0.5 block">{stats.annualTotal ?? 12} ngày</span>
                </div>
                <div className="text-center sm:text-left border-x border-slate-200/60 px-3 sm:px-6">
                  <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400 block">Đã dùng</span>
                  <span className="text-lg sm:text-xl font-black text-blue-600 mt-0.5 block">{stats.annualUsed ?? 0} ngày</span>
                </div>
                <div className="text-center sm:text-left">
                  <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400 block">Chờ duyệt</span>
                  <span className="text-lg sm:text-xl font-black text-amber-600 mt-0.5 block">{stats.annualPending ?? 0} ngày</span>
                </div>
              </div>
            </div>

            {/* Thanh tiến độ trực quan */}
            <div className="space-y-2 pt-2 border-t border-slate-100">
              <div className="flex items-center justify-between text-xs font-semibold text-slate-500">
                <span>Tiến độ sử dụng quỹ phép</span>
                <span>
                  {Math.round((((stats.annualUsed || 0) + (stats.annualPending || 0)) / 12) * 100)}% ({((stats.annualUsed || 0) + (stats.annualPending || 0))} / 12 ngày)
                </span>
              </div>
              <div className="w-full bg-slate-100 rounded-full h-3 overflow-hidden flex">
                {/* Đã dùng (xanh) */}
                <div
                  className="bg-blue-600 h-3 transition-all"
                  style={{ width: `${Math.min(100, ((stats.annualUsed || 0) / 12) * 100)}%` }}
                  title={`Đã duyệt: ${stats.annualUsed || 0} ngày`}
                />
                {/* Chờ duyệt (vàng) */}
                <div
                  className="bg-amber-400 h-3 transition-all"
                  style={{ width: `${Math.min(100 - (((stats.annualUsed || 0) / 12) * 100), ((stats.annualPending || 0) / 12) * 100)}%` }}
                  title={`Chờ duyệt: ${stats.annualPending || 0} ngày`}
                />
              </div>
              <div className="flex items-center gap-4 text-[11px] text-slate-400 pt-1">
                <span className="flex items-center gap-1.5"><span className="w-2.5 h-2.5 rounded-full bg-blue-600 inline-block" /> Đã duyệt nghỉ</span>
                <span className="flex items-center gap-1.5"><span className="w-2.5 h-2.5 rounded-full bg-amber-400 inline-block" /> Đang chờ duyệt</span>
                <span className="flex items-center gap-1.5"><span className="w-2.5 h-2.5 rounded-full bg-slate-200 inline-block" /> Còn lại</span>
              </div>
            </div>
          </div>
        )}
      </div>

      {/* Đơn gần đây */}
      <div className="bg-white rounded-3xl border border-slate-100 p-6 shadow-xs">
        <div className="flex items-center justify-between mb-6">
          <div className="flex items-center gap-2">
            <History className="w-5 h-5 text-blue-600" />
            <h3 className="text-base font-bold text-slate-800">Đơn xin nghỉ gần đây</h3>
          </div>
          <Link
            to="/employee/my-requests"
            className="text-xs font-bold text-blue-600 hover:text-blue-800 transition-colors"
          >
            Xem toàn bộ lịch sử &rarr;
          </Link>
        </div>

        {loading ? (
          <div className="space-y-3">
            <Skeleton className="h-12 w-full rounded-xl" />
            <Skeleton className="h-12 w-full rounded-xl" />
          </div>
        ) : recentRequests.length === 0 ? (
          <EmptyState
            icon={CalendarCheck}
            title="Chưa có đơn xin nghỉ nào"
            message="Bạn chưa tạo đơn xin nghỉ phép nào trong năm nay."
          />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3 px-4 whitespace-nowrap">Mã đơn</th>
                  <th className="py-3 px-4 whitespace-nowrap">Loại phép</th>
                  <th className="py-3 px-4 whitespace-nowrap">Khoảng thời gian</th>
                  <th className="py-3 px-4 whitespace-nowrap">Số ngày</th>
                  <th className="py-3 px-4 whitespace-nowrap">Trạng thái</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {recentRequests.map((r) => (
                  <tr key={r.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-3 px-4 font-mono font-semibold text-slate-700 whitespace-nowrap">
                      {r.code || `LR-${r.id}`}
                    </td>
                    <td className="py-3 px-4 font-medium text-slate-800 whitespace-nowrap">
                      {r.leaveTypeName || 'Quỹ chung 12 ngày'}
                    </td>
                    <td className="py-3 px-4 text-slate-600 whitespace-nowrap">
                      {formatDate(r.startDate)} - {formatDate(r.endDate)}
                    </td>
                    <td className="py-3 px-4 font-bold text-slate-800 whitespace-nowrap">
                      {r.totalDays} ngày ({r.session === 'FullDay' ? 'Cả ngày' : r.session === 'Morning' ? 'Sáng' : 'Chiều'})
                    </td>
                    <td className="py-3 px-4 whitespace-nowrap">
                      <Badge status={r.status} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
};
