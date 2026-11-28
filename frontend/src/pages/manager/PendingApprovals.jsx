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
import { formatDate } from '../../utils/formatDate';
import { Check, X, FileText, Search, User, Filter, MessageSquare, Loader2, CheckSquare } from 'lucide-react';
import toast from 'react-hot-toast';

export const PendingApprovals = () => {
  const { user } = useAuth();
  const [requests, setRequests] = useState([]);
  const [loading, setLoading] = useState(true);
  const [statusFilter, setStatusFilter] = useState('Pending');
  const [selectedYear, setSelectedYear] = useState(new Date().getFullYear());
  const [searchTerm, setSearchTerm] = useState('');

  // Approve State
  const [approveTarget, setApproveTarget] = useState(null);
  const [approving, setApproving] = useState(false);

  // Reject State
  const [rejectTarget, setRejectTarget] = useState(null);
  const [rejectNote, setRejectNote] = useState('');
  const [rejecting, setRejecting] = useState(false);

  // Attachment Preview Modal
  const [previewAttachmentUrl, setPreviewAttachmentUrl] = useState(null);

  useEffect(() => {
    fetchRequests();
    const handleNotif = () => fetchRequests();
    window.addEventListener('notification-received', handleNotif);
    return () => window.removeEventListener('notification-received', handleNotif);
  }, [statusFilter, selectedYear]);

  const fetchRequests = async () => {
    setLoading(true);
    try {
      const res = await leaveApi.getRequests({
        status: statusFilter === 'All' ? undefined : statusFilter,
        year: selectedYear || undefined,
        searchTerm: searchTerm || undefined,
        pageSize: 50,
      });
      setRequests(res.items || res.data || []);
    } catch (err) {
      toast.error('Lỗi khi tải danh sách đơn duyệt.');
    } finally {
      setLoading(false);
    }
  };

  const handleApprove = async () => {
    if (!approveTarget) return;
    setApproving(true);
    try {
      await leaveApi.approveRequest(approveTarget.id, 'Đã phê duyệt đơn nghỉ phép.');
      toast.success(`Đã duyệt đơn nghỉ phép cho ${approveTarget.employeeName}!`);
      setApproveTarget(null);
      fetchRequests();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi phê duyệt đơn.');
    } finally {
      setApproving(false);
    }
  };

  const handleReject = async (e) => {
    e.preventDefault();
    if (!rejectTarget) return;
    if (!rejectNote.trim()) {
      toast.error('Vui lòng nhập lý do từ chối đơn.');
      return;
    }

    setRejecting(true);
    try {
      await leaveApi.rejectRequest(rejectTarget.id, rejectNote.trim());
      toast.success(`Đã từ chối đơn nghỉ phép của ${rejectTarget.employeeName}.`);
      setRejectTarget(null);
      setRejectNote('');
      fetchRequests();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi từ chối đơn.');
    } finally {
      setRejecting(false);
    }
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div>
        <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Duyệt đơn nghỉ phép phòng ban</h1>
        <p className="text-sm text-slate-500 mt-1">
          Xem xét, phê duyệt hoặc từ chối đơn xin nghỉ phép của nhân viên theo phân quyền quản lý.
        </p>
      </div>

      {/* Filter Bar */}
      <div className="bg-white rounded-2xl border border-slate-100 p-4 flex flex-col sm:flex-row items-center justify-between gap-4 shadow-xs">
        <div className="flex items-center gap-1 overflow-x-auto w-full sm:w-auto">
          {[
            { label: 'Cần duyệt (Pending)', val: 'Pending' },
            { label: 'Đã duyệt', val: 'Approved' },
            { label: 'Đã từ chối', val: 'Rejected' },
            { label: 'Tất cả đơn', val: 'All' },
          ].map((st) => (
            <button
              key={st.val}
              onClick={() => setStatusFilter(st.val)}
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

        <div className="flex items-center gap-2 w-full sm:w-auto">
          <YearSelector
            selectedYear={selectedYear}
            onChange={setSelectedYear}
            showAllOption={true}
            allLabel="Tất cả các năm"
          />
          <input
            type="text"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            onKeyDown={(e) => e.key === 'Enter' && fetchRequests()}
            placeholder="Tìm theo tên NV..."
            className="w-full sm:w-60 px-3.5 py-1.5 bg-slate-50 border border-slate-200 rounded-xl text-xs focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
          />
        </div>
      </div>

      {/* Table */}
      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {loading ? (
          <div className="p-6">
            <TableSkeleton rows={5} cols={7} />
          </div>
        ) : requests.length === 0 ? (
          <EmptyState
            icon={CheckSquare}
            title="Không có đơn xin nghỉ nào"
            message="Hiện không có đơn xin nghỉ phép nào cần xử lý trong danh mục này."
          />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3.5 px-6 whitespace-nowrap">Mã đơn</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Nhân viên</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Phòng ban</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Thời gian & Ca</th>
                  <th className="py-3.5 px-4 min-w-[220px]">Lý do xin nghỉ</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Trạng thái</th>
                  <th className="py-3.5 px-6 text-right whitespace-nowrap">Phê duyệt</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {requests.map((r) => (
                  <tr key={r.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-4 px-6 font-mono font-bold text-slate-700 whitespace-nowrap">
                      {r.code || `LR-${r.id}`}
                    </td>
                    <td className="py-4 px-4 whitespace-nowrap">
                      <div className="font-bold text-slate-800">{r.employeeName}</div>
                      <span className="text-[11px] text-slate-400">{r.employeeCode}</span>
                    </td>
                    <td className="py-4 px-4 text-xs font-semibold text-slate-600 whitespace-nowrap">
                      {r.department}
                    </td>
                    <td className="py-4 px-4 whitespace-nowrap">
                      <div className="font-semibold text-slate-800">
                        {formatDate(r.startDate)} &rarr; {formatDate(r.endDate)}
                      </div>
                      <span className="text-xs text-blue-600 font-bold">
                        {r.totalDays} ngày ({r.session === 'FullDay' ? 'Cả ngày' : r.session === 'Morning' ? 'Sáng' : 'Chiều'})
                      </span>
                    </td>
                    <td className="py-4 px-4 min-w-[220px] max-w-sm">
                      <p className="text-xs sm:text-sm font-medium text-slate-800 line-clamp-2" title={r.reason}>{r.reason}</p>
                      {r.attachmentUrl && (
                        <button
                          type="button"
                          onClick={() => setPreviewAttachmentUrl(r.attachmentUrl)}
                          className="inline-flex items-center gap-1 text-[11px] text-blue-600 hover:text-blue-800 hover:underline mt-1 font-semibold cursor-pointer"
                        >
                          <FileText className="w-3.5 h-3.5" />
                          Xem minh chứng
                        </button>
                      )}
                    </td>
                    <td className="py-4 px-4 whitespace-nowrap">
                      <Badge status={r.status} />
                    </td>
                    <td className="py-4 px-6 text-right whitespace-nowrap">
                      {r.status === 'Pending' ? (
                        <div className="inline-flex items-center gap-2">
                          <button
                            onClick={() => setApproveTarget(r)}
                            className="inline-flex items-center gap-1 px-3 py-1.5 bg-emerald-600 hover:bg-emerald-700 text-white rounded-xl text-xs font-bold transition-all shadow-xs cursor-pointer"
                          >
                            <Check className="w-3.5 h-3.5" />
                            Duyệt
                          </button>
                          <button
                            onClick={() => {
                              setRejectTarget(r);
                              setRejectNote('');
                            }}
                            className="inline-flex items-center gap-1 px-3 py-1.5 bg-rose-50 hover:bg-rose-100 text-rose-700 border border-rose-200 rounded-xl text-xs font-bold transition-all cursor-pointer"
                          >
                            <X className="w-3.5 h-3.5" />
                            Từ chối
                          </button>
                        </div>
                      ) : (
                        <span className="text-xs text-slate-400">
                          {r.reviewerName ? `Duyệt bởi ${r.reviewerName}` : 'Hoàn tất'}
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Confirm Approve Dialog */}
      <ConfirmDialog
        isOpen={!!approveTarget}
        onClose={() => setApproveTarget(null)}
        onConfirm={handleApprove}
        title="Duyệt đơn xin nghỉ phép"
        message={`Bạn xác nhận duyệt đơn xin nghỉ ${approveTarget?.totalDays} ngày của nhân viên "${approveTarget?.employeeName}"? Quỹ phép của nhân viên sẽ tự động được cập nhật.`}
        confirmText="Xác nhận duyệt"
        loading={approving}
      />

      {/* Attachment Preview Modal */}
      <AttachmentPreviewModal
        isOpen={!!previewAttachmentUrl}
        onClose={() => setPreviewAttachmentUrl(null)}
        attachmentUrl={previewAttachmentUrl}
      />

      {/* Modal Reject (Bắt buộc có ReviewNote) */}
      <Modal
        isOpen={!!rejectTarget}
        onClose={() => setRejectTarget(null)}
        title="Từ chối đơn xin nghỉ phép"
      >
        <form onSubmit={handleReject} className="space-y-4">
          <p className="text-sm text-slate-600">
            Từ chối đơn xin nghỉ của nhân viên: <strong>{rejectTarget?.employeeName}</strong>.
            Số ngày phép đang giữ chỗ sẽ được hoàn trả lại quỹ phép.
          </p>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
              Lý do từ chối <span className="text-rose-500">* (Bắt buộc)</span>
            </label>
            <textarea
              required
              rows={3}
              value={rejectNote}
              onChange={(e) => setRejectNote(e.target.value)}
              placeholder="Nhập lý do từ chối để thông báo cho nhân viên..."
              className="w-full px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-rose-500 font-medium"
            />
          </div>

          <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-100">
            <button
              type="button"
              onClick={() => setRejectTarget(null)}
              className="px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={rejecting}
              className="inline-flex items-center gap-2 px-5 py-2 bg-rose-600 hover:bg-rose-700 text-white font-bold text-sm rounded-xl transition-all disabled:opacity-50 cursor-pointer shadow-xs"
            >
              {rejecting && <Loader2 className="w-4 h-4 animate-spin" />}
              {rejecting ? 'Đang từ chối...' : 'Xác nhận từ chối'}
            </button>
          </div>
        </form>
      </Modal>
    </div>
  );
};
