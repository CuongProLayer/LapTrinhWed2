import React, { useState, useEffect } from 'react';
import { reportApi, adminApi } from '../../api/reportApi';
import { Skeleton } from '../../components/common/LoadingSkeleton';
import { YearSelector } from '../../components/common/YearSelector';
import { InitializeYearModal } from '../../components/admin/InitializeYearModal';
import {
  Users,
  Clock,
  CalendarCheck2,
  CalendarPlus,
  FileSpreadsheet,
  TrendingUp,
  Download,
  Building2,
} from 'lucide-react';
import {
  ResponsiveContainer,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  Tooltip,
  CartesianGrid,
  Legend,
} from 'recharts';
import toast from 'react-hot-toast';

export const AdminDashboard = () => {
  const [stats, setStats] = useState(null);
  const [usersCount, setUsersCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [exporting, setExporting] = useState(false);
  const [selectedYear, setSelectedYear] = useState(new Date().getFullYear());
  const [isInitModalOpen, setIsInitModalOpen] = useState(false);

  useEffect(() => {
    fetchStats();
  }, [selectedYear]);

  const fetchStats = async () => {
    setLoading(true);
    try {
      const [res, uRes] = await Promise.all([
        reportApi.getDashboardStats(selectedYear),
        adminApi.getUsers({ pageNumber: 1, pageSize: 1 }),
      ]);
      const dashboardData = res.data || res;
      setStats(dashboardData);
      setUsersCount(dashboardData?.totalEmployees ?? uRes.totalCount ?? 0);
    } catch (err) {
      toast.error('Lỗi khi tải dữ liệu thống kê.');
    } finally {
      setLoading(false);
    }
  };

  const handleExportExcel = async () => {
    setExporting(true);
    try {
      await reportApi.exportExcel(selectedYear);
      toast.success('Xuất file Excel báo cáo thành công!');
    } catch (err) {
      toast.error('Lỗi khi xuất file Excel.');
    } finally {
      setExporting(false);
    }
  };

  const monthlyChartData = (stats?.monthlyStats || []).map((m) => ({
    name: `T${m.month}`,
    'Số ngày nghỉ': m.totalDays,
    'Số lượt đơn': m.totalRequests,
  }));

  const departmentChartData = (stats?.departmentStats || []).map((d) => ({
    name: d.departmentName,
    'Số ngày nghỉ': d.totalDaysTaken,
    'Nhân sự': d.totalEmployees,
  }));

  return (
    <div className="space-y-8">
      {/* Top Banner */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Dashboard Quản trị & Báo cáo</h1>
          <p className="text-sm text-slate-500 mt-1">Tổng hợp số liệu ngày nghỉ, nhân sự và biến động phép toàn công ty.</p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <button
            onClick={() => setIsInitModalOpen(true)}
            className="inline-flex items-center gap-2 px-4 py-2.5 bg-gradient-to-r from-indigo-600 to-blue-600 hover:from-indigo-700 hover:to-blue-700 text-white font-bold text-sm rounded-xl shadow-md shadow-indigo-600/20 transition-all cursor-pointer"
          >
            <CalendarPlus className="w-4 h-4" />
            Khởi tạo quỹ năm mới
          </button>

          <YearSelector
            selectedYear={selectedYear}
            onChange={(y) => setSelectedYear(y)}
          />

          <button
            onClick={handleExportExcel}
            disabled={exporting}
            className="inline-flex items-center gap-2 px-4 py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-sm rounded-xl shadow-md shadow-emerald-600/20 transition-all cursor-pointer disabled:opacity-50"
          >
            <Download className="w-4 h-4" />
            {exporting ? 'Đang xuất Excel...' : 'Xuất Báo cáo Excel'}
          </button>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
        {loading ? (
          Array.from({ length: 4 }).map((_, idx) => (
            <Skeleton key={idx} className="h-32 rounded-3xl" />
          ))
        ) : (
          <>
            <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs">
              <div className="flex items-center justify-between">
                <span className="p-3 bg-blue-50 text-blue-600 rounded-2xl">
                  <Users className="w-6 h-6" />
                </span>
                <span className="text-xs font-bold text-slate-400 uppercase tracking-wider">Tổng nhân sự</span>
              </div>
              <div className="mt-4">
                <h3 className="text-3xl font-black text-slate-800">{usersCount || 9}</h3>
                <p className="text-xs text-slate-400 mt-0.5">Tài khoản nhân sự hoạt động</p>
              </div>
            </div>

            <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs">
              <div className="flex items-center justify-between">
                <span className="p-3 bg-amber-50 text-amber-600 rounded-2xl">
                  <Clock className="w-6 h-6" />
                </span>
                <span className="text-xs font-bold text-slate-400 uppercase tracking-wider">Chờ duyệt</span>
              </div>
              <div className="mt-4">
                <h3 className="text-3xl font-black text-amber-600">{stats?.pendingRequestsCount ?? 0}</h3>
                <p className="text-xs text-slate-400 mt-0.5">Đơn cần phê duyệt</p>
              </div>
            </div>

            <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs">
              <div className="flex items-center justify-between">
                <span className="p-3 bg-rose-50 text-rose-600 rounded-2xl">
                  <CalendarCheck2 className="w-6 h-6" />
                </span>
                <span className="text-xs font-bold text-slate-400 uppercase tracking-wider">Nghỉ hôm nay</span>
              </div>
              <div className="mt-4">
                <h3 className="text-3xl font-black text-rose-600">{stats?.employeesOnLeaveTodayCount ?? 0}</h3>
                <p className="text-xs text-slate-400 mt-0.5">Nhân sự vắng mặt hôm nay</p>
              </div>
            </div>

            <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs">
              <div className="flex items-center justify-between">
                <span className="p-3 bg-emerald-50 text-emerald-600 rounded-2xl">
                  <TrendingUp className="w-6 h-6" />
                </span>
                <span className="text-xs font-bold text-slate-400 uppercase tracking-wider">Đã duyệt</span>
              </div>
              <div className="mt-4">
                <h3 className="text-3xl font-black text-emerald-600">{stats?.approvedRequestsCount ?? 0}</h3>
                <p className="text-xs text-slate-400 mt-0.5">Đơn nghỉ đã chấp thuận</p>
              </div>
            </div>
          </>
        )}
      </div>

      {/* Biểu đồ */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-8">
        {/* Biểu đồ theo 12 Tháng */}
        <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs">
          <div className="flex items-center justify-between mb-6">
            <h3 className="text-base font-bold text-slate-800">Biểu đồ ngày nghỉ theo tháng (Năm {selectedYear})</h3>
            <span className="text-xs text-slate-400 font-medium">Đơn vị: Ngày</span>
          </div>

          <div className="h-72 w-full">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={monthlyChartData}>
                <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#f1f5f9" />
                <XAxis dataKey="name" stroke="#94a3b8" fontSize={12} tickLine={false} />
                <YAxis stroke="#94a3b8" fontSize={12} tickLine={false} />
                <Tooltip
                  contentStyle={{
                    backgroundColor: '#1e293b',
                    borderRadius: '12px',
                    color: '#fff',
                    border: 'none',
                    fontSize: '12px',
                  }}
                />
                <Legend />
                <Bar dataKey="Số ngày nghỉ" fill="#3b82f6" radius={[6, 6, 0, 0]} />
                <Bar dataKey="Số lượt đơn" fill="#818cf8" radius={[6, 6, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        {/* Biểu đồ theo Phòng ban */}
        <div className="bg-white rounded-3xl p-6 border border-slate-100 shadow-xs">
          <div className="flex items-center justify-between mb-6">
            <h3 className="text-base font-bold text-slate-800">Ngày nghỉ theo phòng ban</h3>
            <span className="text-xs text-slate-400 font-medium">Năm {selectedYear}</span>
          </div>

          <div className="h-72 w-full">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={departmentChartData} layout="vertical">
                <CartesianGrid strokeDasharray="3 3" horizontal={false} stroke="#f1f5f9" />
                <XAxis type="number" stroke="#94a3b8" fontSize={12} tickLine={false} />
                <YAxis dataKey="name" type="category" stroke="#94a3b8" fontSize={11} width={130} tickLine={false} />
                <Tooltip
                  contentStyle={{
                    backgroundColor: '#1e293b',
                    borderRadius: '12px',
                    color: '#fff',
                    border: 'none',
                    fontSize: '12px',
                  }}
                />
                <Legend />
                <Bar dataKey="Số ngày nghỉ" fill="#10b981" radius={[0, 6, 6, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>
      </div>

      <InitializeYearModal
        isOpen={isInitModalOpen}
        onClose={() => setIsInitModalOpen(false)}
        onSuccess={(newYear) => {
          setSelectedYear(newYear);
          fetchStats();
        }}
      />
    </div>
  );
};
