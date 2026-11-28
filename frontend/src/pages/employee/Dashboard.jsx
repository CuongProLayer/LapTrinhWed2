import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { leaveApi } from '../../api/leaveApi';
import { Badge } from '../../components/common/Badge';
import { Skeleton } from '../../components/common/LoadingSkeleton';
import { CalendarPlus, CalendarCheck, Clock, CheckCircle2, History, AlertCircle } from 'lucide-react';
import toast from 'react-hot-toast';

export const EmployeeDashboard = () => {
  const { user } = useAuth();
  const [summary, setSummary] = useState(null);
  const [recentRequests, setRecentRequests] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchDashboardData();
  }, [user]);

  const fetchDashboardData = async () => {
    if (!user?.id) return;
    setLoading(true);
    try {
      const [sumRes, reqRes] = await Promise.all([
        leaveApi.getEmployeeSummary(user.id),
        leaveApi.getRequests({ userId: user.id, pageNumber: 1, pageSize: 5 }),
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
  const currentYear = stats.year || new Date().getFullYear();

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

      {/* Quỹ phép cards */}
      <div>
        <h2 className="text-lg font-bold text-slate-800 mb-4 tracking-tight">
          Tổng quan quỹ phép năm {currentYear}
        </h2>

        {loading ? (
          <div className="grid grid-cols-1 md:grid-cols-3 gap-5">
            <Skeleton className="h-44 rounded-3xl" />
            <Skeleton className="h-44 rounded-3xl" />
            <Skeleton className="h-44 rounded-3xl" />
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-3 gap-5">
            {/* Phép năm */}
            <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs hover:shadow-md transition-all">
              <div className="flex items-center justify-between mb-4">
                <span className="p-3 bg-blue-50 text-blue-600 rounded-2xl font-bold text-sm">
                  Phép năm
                </span>
                <span className="text-xs font-semibold px-2.5 py-1 bg-emerald-50 text-emerald-700 rounded-full border border-emerald-100">
                  Hưởng lương
                </span>
              </div>
              <div className="flex items-baseline justify-between mb-4">
                <div>
                  <p className="text-3xl font-black text-slate-800">
                    {stats.annualRemaining ?? 12}
                  </p>
                  <p className="text-xs font-semibold text-slate-400 mt-0.5">Số ngày còn lại</p>
                </div>
                <div className="text-right text-xs space-y-1">
                  <div className="text-slate-500">Tổng cấp: <strong className="text-slate-700">{stats.annualTotal ?? 12}</strong></div>
                  <div className="text-slate-500">Đã dùng: <strong className="text-blue-600">{stats.annualUsed ?? 0}</strong></div>
                  <div className="text-slate-500">Chờ duyệt: <strong className="text-amber-600">{stats.annualPending ?? 0}</strong></div>
                </div>
              </div>
              <div className="w-full bg-slate-100 rounded-full h-2 overflow-hidden">
                <div
                  className="bg-blue-600 h-2 rounded-full"
                  style={{
                    width: `${Math.min(100, (((stats.annualUsed || 0) + (stats.annualPending || 0)) / (stats.annualTotal || 12)) * 100)}%`,
                  }}
                />
              </div>
            </div>

            {/* Nghỉ ốm */}
            <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs hover:shadow-md transition-all">
              <div className="flex items-center justify-between mb-4">
                <span className="p-3 bg-emerald-50 text-emerald-600 rounded-2xl font-bold text-sm">
                  Nghỉ ốm đau
                </span>
                <span className="text-xs font-semibold px-2.5 py-1 bg-slate-100 text-slate-600 rounded-full">
                  BHXH / Y tế
                </span>
              </div>
              <div className="flex items-baseline justify-between mb-4">
                <div>
                  <p className="text-3xl font-black text-slate-800">
                    {Math.max(0, 10 - (stats.sickUsed || 0))}
                  </p>
                  <p className="text-xs font-semibold text-slate-400 mt-0.5">Khả dụng (Chuẩn 10 ngày)</p>
                </div>
                <div className="text-right text-xs space-y-1">
                  <div className="text-slate-500">Đã nghỉ: <strong className="text-emerald-600">{stats.sickUsed ?? 0}</strong> ngày</div>
                  <div className="text-slate-400">Yêu cầu giấy khám</div>
                </div>
              </div>
              <div className="w-full bg-slate-100 rounded-full h-2 overflow-hidden">
                <div
                  className="bg-emerald-500 h-2 rounded-full"
                  style={{ width: `${Math.min(100, ((stats.sickUsed || 0) / 10) * 100)}%` }}
                />
              </div>
            </div>

            {/* Nghỉ không lương */}
            <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs hover:shadow-md transition-all">
              <div className="flex items-center justify-between mb-4">
                <span className="p-3 bg-purple-50 text-purple-600 rounded-2xl font-bold text-sm">
                  Nghỉ không lương
                </span>
                <span className="text-xs font-semibold px-2.5 py-1 bg-purple-50 text-purple-700 rounded-full border border-purple-100">
                  Việc riêng
                </span>
              </div>
              <div className="flex items-baseline justify-between mb-4">
                <div>
                  <p className="text-3xl font-black text-slate-800">
                    {stats.unpaidUsed ?? 0}
                  </p>
                  <p className="text-xs font-semibold text-slate-400 mt-0.5">Tổng ngày đã nghỉ</p>
                </div>
                <div className="text-right text-xs space-y-1">
                  <div className="text-slate-400">Không trừ quỹ phép năm</div>
                  <div className="text-slate-500">Cần Trưởng phòng duyệt</div>
                </div>
              </div>
              <div className="w-full bg-slate-100 rounded-full h-2 overflow-hidden">
                <div className="bg-purple-500 h-2 rounded-full" style={{ width: '100%' }} />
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
          <div className="py-8 text-center text-slate-400 text-sm">
            Bạn chưa có đơn xin nghỉ phép nào.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3 px-4">Mã đơn</th>
                  <th className="py-3 px-4">Loại phép</th>
                  <th className="py-3 px-4">Khoảng thời gian</th>
                  <th className="py-3 px-4">Số ngày</th>
                  <th className="py-3 px-4">Trạng thái</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {recentRequests.map((r) => (
                  <tr key={r.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-3 px-4 font-mono font-semibold text-slate-700">
                      {r.code || `LR-${r.id}`}
                    </td>
                    <td className="py-3 px-4 font-medium text-slate-800">
                      {r.leaveTypeName || 'Phép năm'}
                    </td>
                    <td className="py-3 px-4 text-slate-600">
                      {new Date(r.startDate).toLocaleDateString('vi-VN')} -{' '}
                      {new Date(r.endDate).toLocaleDateString('vi-VN')}
                    </td>
                    <td className="py-3 px-4 font-bold text-slate-800">
                      {r.totalDays} ngày ({r.session === 'FullDay' ? 'Cả ngày' : r.session === 'Morning' ? 'Sáng' : 'Chiều'})
                    </td>
                    <td className="py-3 px-4">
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
