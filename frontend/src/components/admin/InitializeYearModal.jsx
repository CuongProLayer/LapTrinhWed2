import React, { useState } from 'react';
import { Modal } from '../common/Modal';
import { CalendarPlus, AlertCircle, CheckCircle2 } from 'lucide-react';
import { leaveApi } from '../../api/leaveApi';
import toast from 'react-hot-toast';

export const InitializeYearModal = ({ isOpen, onClose, onSuccess }) => {
  const currentYear = new Date().getFullYear();
  const [targetYear, setTargetYear] = useState(currentYear + 1);
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    try {
      const res = await leaveApi.initializeYear(Number(targetYear));
      const resultData = res.data || res;
      toast.success(
        resultData?.message ||
        `Đã khởi tạo thành công quỹ nghỉ năm ${targetYear}!`
      );

      // Phát sự kiện cập nhật dropdown danh sách năm trên toàn hệ thống
      window.dispatchEvent(new CustomEvent('available-years-updated'));

      if (onSuccess) {
        onSuccess(Number(targetYear));
      }
      onClose();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi khởi tạo quỹ phép năm mới.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title="Khởi tạo quỹ phép năm mới">
      <form onSubmit={handleSubmit} className="space-y-5">
        <div>
          <label className="block text-sm font-semibold text-slate-700 mb-1.5">
            Chọn năm cần khởi tạo quỹ nghỉ phép
          </label>
          <div className="relative">
            <select
              value={targetYear}
              onChange={(e) => setTargetYear(Number(e.target.value))}
              className="w-full px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-bold text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500/20 focus:border-indigo-600 transition-all cursor-pointer"
            >
              {[currentYear, currentYear + 1, currentYear + 2].map((y) => (
                <option key={y} value={y}>
                  Năm {y} {y === currentYear ? '(Năm hiện tại)' : y === currentYear + 1 ? '(Năm kế tiếp)' : ''}
                </option>
              ))}
            </select>
          </div>
        </div>

        {/* Thông tin quy tắc bắt buộc */}
        <div className="p-4 bg-indigo-50/70 border border-indigo-100 rounded-2xl text-xs text-indigo-900 space-y-2">
          <div className="flex items-start gap-2.5">
            <CheckCircle2 className="w-4 h-4 text-indigo-600 shrink-0 mt-0.5" />
            <p>
              Hệ thống sẽ <strong>tự động cấp mới 12 ngày nghỉ</strong> cho toàn bộ nhân sự đang hoạt động trong năm <strong>{targetYear}</strong>.
            </p>
          </div>
          <div className="flex items-start gap-2.5">
            <AlertCircle className="w-4 h-4 text-amber-600 shrink-0 mt-0.5" />
            <p>
              Dữ liệu nghỉ phép và số dư của các năm trước (ví dụ năm {targetYear - 1}) <strong>được bảo toàn tuyệt đối</strong>, không bị xóa hay ghi đè.
            </p>
          </div>
        </div>

        <div className="flex items-center justify-end gap-3 pt-2">
          <button
            type="button"
            onClick={onClose}
            disabled={loading}
            className="px-4 py-2 rounded-xl text-sm font-semibold text-slate-600 hover:bg-slate-100 transition-colors"
          >
            Hủy bỏ
          </button>
          <button
            type="submit"
            disabled={loading}
            className="inline-flex items-center gap-2 px-5 py-2.5 bg-gradient-to-r from-indigo-600 to-blue-600 hover:from-indigo-700 hover:to-blue-700 text-white font-bold rounded-xl shadow-md shadow-indigo-500/20 text-sm transition-all disabled:opacity-50 cursor-pointer"
          >
            <CalendarPlus className="w-4 h-4" />
            {loading ? 'Đang khởi tạo...' : `Xác nhận cấp quỹ năm ${targetYear}`}
          </button>
        </div>
      </form>
    </Modal>
  );
};
