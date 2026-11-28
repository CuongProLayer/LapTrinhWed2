import React, { useState, useEffect } from 'react';
import { useAuth } from '../../context/AuthContext';
import { leaveApi } from '../../api/leaveApi';
import { Badge } from '../../components/common/Badge';
import { TableSkeleton } from '../../components/common/LoadingSkeleton';
import { ConfirmDialog } from '../../components/common/ConfirmDialog';
import { Modal } from '../../components/common/Modal';
import { YearSelector } from '../../components/common/YearSelector';
import { EmptyState } from '../../components/common/EmptyState';
import { AttachmentPreviewModal } from '../../components/common/AttachmentPreviewModal';
import { formatDate, formatDateTime } from '../../utils/formatDate';
import { Search, Ban, Eye, FileText, ChevronLeft, ChevronRight, CalendarCheck } from 'lucide-react';
import toast from 'react-hot-toast';

export const MyLeaveRequests = () => {
  const { user } = useAuth();
  const [requests, setRequests] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);

  // Filters & Pagination
  const [statusFilter, setStatusFilter] = useState('');
  const [selectedYear, setSelectedYear] = useState(new Date().getFullYear());
  const [searchTerm, setSearchTerm] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 8;

  // Selected for detail / cancel
  const [selectedRequest, setSelectedRequest] = useState(null);
  const [cancelTargetId, setCancelTargetId] = useState(null);
  const [cancelling, setCancelling] = useState(false);

  // Attachment Preview Modal
  const [previewAttachmentUrl, setPreviewAttachmentUrl] = useState(null);

  useEffect(() => {
    fetchRequests();
    const handleNotif = () => fetchRequests();
    window.addEventListener('notification-received', handleNotif);
    return () => window.removeEventListener('notification-received', handleNotif);
  }, [user, statusFilter, selectedYear, page]);

  const fetchRequests = async () => {
    if (!user?.id) return;
    setLoading(true);
    try {
      const res = await leaveApi.getRequests({
        userId: user.id,
        status: statusFilter,
        year: selectedYear || undefined,
        searchTerm: searchTerm || undefined,
        pageNumber: page,
        pageSize,
      });

      setRequests(res.items || res.data || []);
      setTotalCount(res.totalCount || 0);
    } catch (err) {
      toast.error('Lỗi khi tải lịch sử đơn xin nghỉ.');
    } finally {
      setLoading(false);
    }
  };

  const handleSearch = (e) => {
    e.preventDefault();
    setPage(1);
    fetchRequests();
  };

  const handleCancelRequest = async () => {
    if (!cancelTargetId) return;
    setCancelling(true);
    try {
      await leaveApi.cancelRequest(cancelTargetId);
      toast.success('Hủy đơn xin nghỉ thành công! Quỹ phép đã được hoàn lại.');
      setCancelTargetId(null);
      fetchRequests();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Không thể hủy đơn nghỉ phép.');
    } finally {
      setCancelling(false);
    }
  };

  const totalPages = Math.ceil(totalCount / pageSize);

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Lịch sử đơn xin nghỉ</h1>
          <p className="text-sm text-slate-500 mt-1">Theo dõi trạng thái và kết quả phê duyệt các đơn xin nghỉ của bạn.</p>
        </div>
      </div>

      {/* Filter bar */}
      <div className="bg-white rounded-2xl border border-slate-100 p-4 flex flex-col sm:flex-row items-center justify-between gap-4 shadow-xs">
        {/* Status Pills */}
        <div className="flex items-center gap-1 overflow-x-auto w-full sm:w-auto">
          {[
            { label: 'Tất cả', val: '' },
            { label: 'Chờ duyệt', val: 'Pending' },
            { label: 'Đã duyệt', val: 'Approved' },
            { label: 'Từ chối', val: 'Rejected' },
            { label: 'Đã hủy', val: 'Cancelled' },
          ].map((st) => (
            <button
              key={st.val}
              onClick={() => {
                setStatusFilter(st.val);
                setPage(1);
              }}
              className={`px-3.5 py-1.5 rounded-xl text-xs font-semibold whitespace-nowrap transition-all cursor-pointer ${
                statusFilter === st.val
                  ? 'bg-blue-600 text-white shadow-xs'
                  : 'text-slate-600 hover:bg-slate-100'
              }`}
            >
              {st.label}
            </button>
          ))}
        </div>

        {/* Right filters: Year & Search */}
        <div className="flex items-center gap-3 w-full sm:w-auto">
          <YearSelector
            selectedYear={selectedYear}
            onChange={(y) => {
              setSelectedYear(y);
              setPage(1);
            }}
            showAllOption={true}
            allLabel="Tất cả các năm"
          />

          <form onSubmit={handleSearch} className="relative w-full sm:w-60">
            <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
            <input
              type="text"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Tìm theo lý do..."
              className="w-full pl-9 pr-3 py-1.5 bg-slate-50 border border-slate-200 rounded-xl text-xs focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </form>
        </div>
      </div>

      {/* Table */}
      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {loading ? (
          <div className="p-6">
            <TableSkeleton rows={5} cols={6} />
          </div>
        ) : requests.length === 0 ? (
          <EmptyState
            icon={CalendarCheck}
            title="Không tìm thấy đơn xin nghỉ phép nào"
            message="Chưa có bản ghi đơn xin nghỉ phép nào phù hợp với bộ lọc hiện tại."
          />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3.5 px-6 whitespace-nowrap">Mã đơn</th>
                  <th className="py-3.5 px-4 min-w-[200px]">Lý do xin nghỉ</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Thời gian nghỉ</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Số ngày</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Trạng thái</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Ngày tạo</th>
                  <th className="py-3.5 px-6 text-right whitespace-nowrap">Hành động</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {requests.map((r) => (
                  <tr key={r.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-4 px-6 font-mono font-bold text-slate-700 whitespace-nowrap">
                      {r.code || `LR-${r.id}`}
                    </td>
                    <td className="py-4 px-4 font-medium text-slate-800">
                      <p className="line-clamp-2 max-w-xs text-xs sm:text-sm font-medium" title={r.reason}>
                        {r.reason}
                      </p>
                    </td>
                    <td className="py-4 px-4 text-slate-600 font-medium whitespace-nowrap">
                      {formatDate(r.startDate)} &rarr; {formatDate(r.endDate)}
                    </td>
                    <td className="py-4 px-4 font-bold text-slate-800 whitespace-nowrap">
                      {r.totalDays} ngày
                      <span className="block text-[11px] font-normal text-slate-400">
                        {r.session === 'FullDay' ? 'Cả ngày' : r.session === 'Morning' ? 'Sáng' : 'Chiều'}
                      </span>
                    </td>
                    <td className="py-4 px-4 whitespace-nowrap">
                      <Badge status={r.status} />
                    </td>
                    <td className="py-4 px-4 text-xs text-slate-500 whitespace-nowrap">
                      {formatDate(r.createdAt)}
                    </td>
                    <td className="py-4 px-6 text-right space-x-2 whitespace-nowrap">
                      <button
                        onClick={() => setSelectedRequest(r)}
                        className="p-1.5 text-slate-500 hover:text-blue-600 hover:bg-blue-50 rounded-lg transition-colors cursor-pointer"
                        title="Xem chi tiết"
                      >
                        <Eye className="w-4 h-4" />
                      </button>

                      {r.status === 'Pending' && (
                        <button
                          onClick={() => setCancelTargetId(r.id)}
                          className="p-1.5 text-slate-500 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors cursor-pointer"
                          title="Hủy đơn"
                        >
                          <Ban className="w-4 h-4" />
                        </button>
                      )}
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
            <span>Trang {page} / {totalPages} (Tổng {totalCount} đơn)</span>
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

      {/* Modal Detail */}
      <Modal
        isOpen={!!selectedRequest}
        onClose={() => setSelectedRequest(null)}
        title={`Chi tiết đơn ${selectedRequest?.code || ''}`}
      >
        {selectedRequest && (
          <div className="space-y-4 text-sm">
            <div className="grid grid-cols-2 gap-4 p-4 bg-slate-50 rounded-2xl">
              <div>
                <span className="text-xs text-slate-400">Trạng thái</span>
                <div className="mt-1"><Badge status={selectedRequest.status} /></div>
              </div>
              <div>
                <span className="text-xs text-slate-400">Loại phép</span>
                <p className="font-bold text-slate-800 mt-1">{selectedRequest.leaveTypeName || 'Quỹ chung 12 ngày/năm'}</p>
              </div>
              <div>
                <span className="text-xs text-slate-400">Thời gian nghỉ</span>
                <p className="font-semibold text-slate-800 mt-1">
                  {formatDate(selectedRequest.startDate)} - {formatDate(selectedRequest.endDate)}
                </p>
              </div>
              <div>
                <span className="text-xs text-slate-400">Số ngày tính phép</span>
                <p className="font-bold text-blue-600 mt-1">{selectedRequest.totalDays} ngày ({selectedRequest.session === 'FullDay' ? 'Cả ngày' : selectedRequest.session === 'Morning' ? 'Sáng' : 'Chiều'})</p>
              </div>
            </div>

            <div>
              <span className="text-xs text-slate-400">Lý do nghỉ</span>
              <p className="p-3 bg-slate-50 rounded-xl text-slate-700 mt-1 font-medium">{selectedRequest.reason}</p>
            </div>

            {selectedRequest.reviewNote && (
              <div className="p-3 bg-amber-50 border border-amber-100 rounded-xl">
                <span className="text-xs font-bold text-amber-800">
                  Phản hồi từ người duyệt ({selectedRequest.reviewerName || 'Quản lý'}):
                </span>
                <p className="text-xs text-amber-700 mt-1">{selectedRequest.reviewNote}</p>
              </div>
            )}

            {selectedRequest.attachmentUrl && (
              <div>
                <span className="text-xs text-slate-400">Tài liệu minh chứng</span>
                <div className="mt-2">
                  <button
                    type="button"
                    onClick={() => setPreviewAttachmentUrl(selectedRequest.attachmentUrl)}
                    className="inline-flex items-center gap-2 px-3.5 py-2 bg-blue-50 hover:bg-blue-100 text-blue-700 border border-blue-200 rounded-xl text-xs font-bold transition-colors cursor-pointer"
                  >
                    <FileText className="w-4 h-4 text-blue-600" />
                    Xem tài liệu minh chứng
                  </button>
                </div>
              </div>
            )}
          </div>
        )}
      </Modal>

      {/* Attachment Preview Modal */}
      <AttachmentPreviewModal
        isOpen={!!previewAttachmentUrl}
        onClose={() => setPreviewAttachmentUrl(null)}
        attachmentUrl={previewAttachmentUrl}
      />

      {/* Confirm Cancel Dialog */}
      <ConfirmDialog
        isOpen={!!cancelTargetId}
        onClose={() => setCancelTargetId(null)}
        onConfirm={handleCancelRequest}
        title="Hủy đơn xin nghỉ phép"
        message="Bạn có chắc chắn muốn hủy đơn xin nghỉ này không? Số ngày phép đang chờ duyệt sẽ được hoàn trả lại quỹ phép của bạn."
        confirmText="Đồng ý hủy"
        isDanger={true}
        loading={cancelling}
      />
    </div>
  );
};
