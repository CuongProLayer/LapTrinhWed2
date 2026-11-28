import React from 'react';
import { Modal } from './Modal';
import { AlertCircle, AlertTriangle, Loader2 } from 'lucide-react';

export const ConfirmModal = ({
  isOpen,
  onClose,
  onCancel,
  onConfirm,
  title = 'Xác nhận hành động',
  message,
  confirmText = 'Xác nhận',
  cancelText = 'Hủy bỏ',
  variant = 'primary', // 'primary' | 'danger'
  isDanger = false,
  isLoading = false,
  loading = false,
}) => {
  const isDangerous = isDanger || variant === 'danger';
  const busy = isLoading || loading;
  const handleCancel = onCancel || onClose;

  return (
    <Modal isOpen={isOpen} onClose={handleCancel} title={title} maxWidth="max-w-md">
      <div className="flex items-start gap-4 mb-6">
        <div
          className={`p-3 rounded-2xl shrink-0 ${
            isDangerous
              ? 'bg-rose-50 border border-rose-100 text-rose-600'
              : 'bg-blue-50 border border-blue-100 text-blue-600'
          }`}
        >
          {isDangerous ? (
            <AlertTriangle className="w-6 h-6 stroke-[2]" />
          ) : (
            <AlertCircle className="w-6 h-6 stroke-[2]" />
          )}
        </div>
        <div className="flex-1 pt-0.5">
          <p className="text-sm text-slate-700 leading-relaxed font-medium">{message}</p>
        </div>
      </div>

      <div className="flex items-center justify-end gap-2.5 pt-3 border-t border-slate-100">
        <button
          type="button"
          onClick={handleCancel}
          disabled={busy}
          className="px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl transition-colors disabled:opacity-50 cursor-pointer"
        >
          {cancelText}
        </button>
        <button
          type="button"
          onClick={onConfirm}
          disabled={busy}
          className={`inline-flex items-center gap-2 px-5 py-2 text-sm font-bold text-white rounded-xl shadow-xs transition-all disabled:opacity-50 cursor-pointer ${
            isDangerous
              ? 'bg-rose-600 hover:bg-rose-700 shadow-rose-600/20'
              : 'bg-blue-600 hover:bg-blue-700 shadow-blue-600/20'
          }`}
        >
          {busy && <Loader2 className="w-4 h-4 animate-spin" />}
          {busy ? 'Đang xử lý...' : confirmText}
        </button>
      </div>
    </Modal>
  );
};

export default ConfirmModal;
