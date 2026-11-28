import React, { useState, useEffect } from 'react';
import { adminApi } from '../../api/reportApi';
import { TableSkeleton } from '../../components/common/LoadingSkeleton';
import { EmptyState } from '../../components/common/EmptyState';
import { formatDateTime } from '../../utils/formatDate';
import {
  ShieldCheck,
  Search,
  Filter,
  RotateCcw,
  Calendar,
  ChevronLeft,
  ChevronRight,
  Shield,
  Activity,
  User,
  Clock,
  Layers,
  Globe
} from 'lucide-react';
import toast from 'react-hot-toast';

export const AuditLogsManagement = () => {
  const [logs, setLogs] = useState([]);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  // Filters
  const [actionFilter, setActionFilter] = useState('');
  const [searchTerm, setSearchTerm] = useState('');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');

  const actionList = [
    { value: '', label: 'Tất cả hành động' },
    { value: 'CREATE_USER', label: 'Tạo tài khoản (CREATE_USER)' },
    { value: 'DEACTIVATE_USER', label: 'Khóa tài khoản (DEACTIVATE_USER)' },
    { value: 'RESTORE_USER', label: 'Khôi phục tài khoản (RESTORE_USER)' },
    { value: 'RESET_PASSWORD', label: 'Cấp lại mật khẩu (RESET_PASSWORD)' },
    { value: 'CHANGE_PASSWORD', label: 'Đổi mật khẩu cá nhân (CHANGE_PASSWORD)' },
    { value: 'APPROVE_LEAVE', label: 'Phê duyệt đơn nghỉ (APPROVE_LEAVE)' },
    { value: 'REJECT_LEAVE', label: 'Từ chối đơn nghỉ (REJECT_LEAVE)' },
    { value: 'CANCEL_LEAVE', label: 'Hủy đơn nghỉ (CANCEL_LEAVE)' },
    { value: 'INITIALIZE_YEAR_BALANCE', label: 'Khởi tạo quỹ năm (INITIALIZE_YEAR_BALANCE)' },
    { value: 'CREATE_HOLIDAY', label: 'Thêm ngày lễ (CREATE_HOLIDAY)' },
    { value: 'UPDATE_HOLIDAY', label: 'Cập nhật ngày lễ (UPDATE_HOLIDAY)' },
    { value: 'DELETE_HOLIDAY', label: 'Xóa ngày lễ (DELETE_HOLIDAY)' },
    { value: 'DEACTIVATE_DEPARTMENT', label: 'Vô hiệu hóa phòng ban (DEACTIVATE_DEPARTMENT)' },
    { value: 'RESTORE_DEPARTMENT', label: 'Khôi phục phòng ban (RESTORE_DEPARTMENT)' },
  ];

  useEffect(() => {
    fetchLogs();
  }, [page, actionFilter]);

  const fetchLogs = async () => {
    setLoading(true);
    try {
      const params = {
        pageNumber: page,
        pageSize: 15,
        action: actionFilter || undefined,
        searchTerm: searchTerm.trim() || undefined,
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
      };

      const res = await adminApi.getAuditLogs(params);
      setLogs(res.items || []);
      setTotalPages(res.totalPages || 1);
      setTotalCount(res.totalCount || 0);
    } catch (err) {
      toast.error('Lỗi khi tải dữ liệu nhật ký hệ thống.');
    } finally {
      setLoading(false);
    }
  };

  const handleSearch = (e) => {
    e.preventDefault();
    setPage(1);
    fetchLogs();
  };

  const handleResetFilters = () => {
    setActionFilter('');
    setSearchTerm('');
    setFromDate('');
    setToDate('');
    setPage(1);
  };

  const getActionBadge = (action) => {
    if (action?.includes('APPROVE') || action?.includes('RESTORE')) {
      return 'bg-emerald-50 text-emerald-700 border-emerald-200';
    }
    if (action?.includes('REJECT') || action?.includes('DEACTIVATE') || action?.includes('DELETE')) {
      return 'bg-rose-50 text-rose-700 border-rose-200';
    }
    if (action?.includes('PASSWORD')) {
      return 'bg-amber-50 text-amber-700 border-amber-200';
    }
    if (action?.includes('INITIALIZE') || action?.includes('CREATE')) {
      return 'bg-blue-50 text-blue-700 border-blue-200';
    }
    return 'bg-slate-50 text-slate-700 border-slate-200';
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <div className="flex items-center gap-2">
            <span className="p-2 bg-blue-100 text-blue-700 rounded-xl">
              <ShieldCheck className="w-5 h-5" />
            </span>
            <h1 className="text-2xl font-bold text-slate-800 tracking-tight">
              Nhật ký hệ thống (Audit Logs)
            </h1>
          </div>
          <p className="text-sm text-slate-500 mt-1">
            Ghi nhận tự động toàn bộ thao tác nhạy cảm, cấp phát mật khẩu, phê duyệt đơn và thay đổi trạng thái.
          </p>
        </div>

        <button
          onClick={fetchLogs}
          className="inline-flex items-center gap-2 px-4 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 font-semibold text-xs rounded-xl transition-all self-start sm:self-auto cursor-pointer"
        >
          <RotateCcw className="w-3.5 h-3.5" />
          Làm mới
        </button>
      </div>

      {/* Filter Bar */}
      <div className="bg-white p-5 rounded-3xl border border-slate-100 shadow-xs space-y-4">
        <form onSubmit={handleSearch} className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
          {/* Action Filter */}
          <div>
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-1">
              Loại hành động
            </label>
            <select
              value={actionFilter}
              onChange={(e) => {
                setActionFilter(e.target.value);
                setPage(1);
              }}
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            >
              {actionList.map((a) => (
                <option key={a.value} value={a.value}>
                  {a.label}
                </option>
              ))}
            </select>
          </div>

          {/* Search Term */}
          <div>
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-1">
              Tìm kiếm nội dung
            </label>
            <div className="relative">
              <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                placeholder="Người thực hiện, nội dung, IP..."
                className="w-full pl-9 pr-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
              />
            </div>
          </div>

          {/* From Date */}
          <div>
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-1">
              Từ ngày
            </label>
            <input
              type="date"
              value={fromDate}
              onChange={(e) => setFromDate(e.target.value)}
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          {/* To Date */}
          <div>
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-1">
              Đến ngày
            </label>
            <input
              type="date"
              value={toDate}
              onChange={(e) => setToDate(e.target.value)}
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          {/* Filter Actions */}
          <div className="sm:col-span-2 lg:col-span-4 flex items-center justify-end gap-2 pt-2 border-t border-slate-100">
            <button
              type="button"
              onClick={handleResetFilters}
              className="px-4 py-2 text-xs font-semibold text-slate-600 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
            >
              Đặt lại bộ lọc
            </button>
            <button
              type="submit"
              className="px-5 py-2 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-xs transition-all cursor-pointer"
            >
              Tìm kiếm
            </button>
          </div>
        </form>
      </div>

      {/* Logs Table */}
      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {loading ? (
          <div className="p-6">
            <TableSkeleton rows={8} cols={6} />
          </div>
        ) : logs.length === 0 ? (
          <EmptyState
            icon={ShieldCheck}
            title="Không có nhật ký nào"
            message="Không tìm thấy thao tác hệ thống nào phù hợp với bộ lọc tìm kiếm hiện tại."
          />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3.5 px-6 whitespace-nowrap">Thời gian</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Người thực hiện</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Hành động</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Đối tượng</th>
                  <th className="py-3.5 px-6 min-w-[260px]">Mô tả chi tiết</th>
                  <th className="py-3.5 px-4 text-right whitespace-nowrap">IP Address</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {logs.map((log) => (
                  <tr key={log.id} className="hover:bg-slate-50/50 transition-colors">
                    {/* Timestamp */}
                    <td className="py-4 px-6 whitespace-nowrap">
                      <div className="flex items-center gap-2 text-slate-700 font-semibold text-xs">
                        <Clock className="w-3.5 h-3.5 text-slate-400" />
                        {formatDateTime(log.createdAt)}
                      </div>
                    </td>

                    {/* Actor */}
                    <td className="py-4 px-4 whitespace-nowrap">
                      <div className="flex items-center gap-2">
                        <div className="w-7 h-7 rounded-lg bg-slate-100 flex items-center justify-center text-slate-600 font-bold text-xs">
                          {log.actorName ? log.actorName.charAt(0).toUpperCase() : 'U'}
                        </div>
                        <div>
                          <div className="font-bold text-slate-800 text-xs">{log.actorName || 'Hệ thống'}</div>
                          <span className="text-[10px] font-semibold text-slate-400 uppercase tracking-wider">
                            {log.actorRole || 'System'}
                          </span>
                        </div>
                      </div>
                    </td>

                    {/* Action */}
                    <td className="py-4 px-4 whitespace-nowrap">
                      <span
                        className={`inline-block text-[11px] font-bold px-2.5 py-1 rounded-full border ${getActionBadge(
                          log.action
                        )}`}
                      >
                        {log.action}
                      </span>
                    </td>

                    {/* Target */}
                    <td className="py-4 px-4 whitespace-nowrap">
                      <div className="text-xs font-semibold text-slate-700">
                        {log.targetEntity || '-'}
                      </div>
                      {log.targetId && (
                        <span className="text-[10px] font-mono text-slate-400">
                          #{log.targetId}
                        </span>
                      )}
                    </td>

                    {/* Description */}
                    <td className="py-4 px-6 min-w-[260px] text-xs text-slate-600">
                      <p className="line-clamp-2 leading-relaxed">{log.description || '-'}</p>
                    </td>

                    {/* IP Address */}
                    <td className="py-4 px-4 text-right whitespace-nowrap">
                      <span className="font-mono text-[11px] text-slate-400 bg-slate-50 px-2 py-1 rounded-md border border-slate-100">
                        {log.ipAddress || '127.0.0.1'}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {/* Pagination */}
        {totalPages > 1 && (
          <div className="p-4 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
            <span>
              Trang {page} / {totalPages} (Tổng {totalCount} bản ghi nhật ký)
            </span>
            <div className="flex items-center gap-1">
              <button
                disabled={page <= 1}
                onClick={() => setPage((p) => p - 1)}
                className="p-1.5 rounded-lg border border-slate-200 disabled:opacity-40 hover:bg-slate-100 cursor-pointer"
              >
                <ChevronLeft className="w-4 h-4" />
              </button>
              <button
                disabled={page >= totalPages}
                onClick={() => setPage((p) => p + 1)}
                className="p-1.5 rounded-lg border border-slate-200 disabled:opacity-40 hover:bg-slate-100 cursor-pointer"
              >
                <ChevronRight className="w-4 h-4" />
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};
