import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { authApi } from '../../api/authApi';
import {
  KeyRound,
  Eye,
  EyeOff,
  ShieldAlert,
  Check,
  X,
  Lock,
  ArrowRight,
} from 'lucide-react';
import toast from 'react-hot-toast';

export const ChangePasswordModal = ({ isOpen, onClose, isForced = false }) => {
  const { logout } = useAuth();
  const navigate = useNavigate();

  const [formData, setFormData] = useState({
    currentPassword: '',
    newPassword: '',
    confirmNewPassword: '',
  });

  const [showCurrent, setShowCurrent] = useState(false);
  const [showNew, setShowNew] = useState(false);
  const [showConfirm, setShowConfirm] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  if (!isOpen) return null;

  // Password rules validation
  const hasMinLength = formData.newPassword.length >= 8;
  const hasUppercase = /[A-Z]/.test(formData.newPassword);
  const hasLowercase = /[a-z]/.test(formData.newPassword);
  const hasNumber = /\d/.test(formData.newPassword);
  const isMatch =
    formData.newPassword && formData.newPassword === formData.confirmNewPassword;

  const isFormValid =
    formData.currentPassword &&
    hasMinLength &&
    hasUppercase &&
    hasLowercase &&
    hasNumber &&
    isMatch;

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (!isFormValid) {
      if (!isMatch) {
        toast.error('Mật khẩu xác nhận không khớp với mật khẩu mới.');
      } else {
        toast.error('Mật khẩu mới chưa đáp ứng đầy đủ yêu cầu bảo mật.');
      }
      return;
    }

    if (formData.newPassword === formData.currentPassword) {
      toast.error('Mật khẩu mới không được trùng với mật khẩu hiện tại.');
      return;
    }

    setSubmitting(true);
    try {
      await authApi.changePassword({
        currentPassword: formData.currentPassword.trim(),
        newPassword: formData.newPassword.trim(),
        confirmNewPassword: formData.confirmNewPassword.trim(),
      });

      toast.success(
        'Đổi mật khẩu thành công! Vui lòng đăng nhập lại bằng mật khẩu mới.'
      );

      // Thu hồi phiên hiện tại và điều hướng về trang đăng nhập
      await logout();
      navigate('/login');
    } catch (err) {
      const msg =
        err.response?.data?.message ||
        err.response?.data?.errors?.[0] ||
        'Lỗi khi đổi mật khẩu.';
      toast.error(msg);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/60 backdrop-blur-sm animate-in fade-in duration-200">
      <div
        className="w-full max-w-md bg-white rounded-3xl shadow-2xl border border-slate-100 overflow-hidden animate-in zoom-in-95 duration-200"
        onClick={(e) => e.stopPropagation()}
      >
        {/* Header */}
        <div
          className={`p-6 border-b flex items-start justify-between ${
            isForced
              ? 'bg-amber-50/70 border-amber-100'
              : 'bg-slate-50 border-slate-100'
          }`}
        >
          <div className="flex items-start gap-3">
            <div
              className={`p-2.5 rounded-2xl ${
                isForced
                  ? 'bg-amber-500 text-white shadow-md shadow-amber-500/20'
                  : 'bg-blue-600 text-white shadow-md shadow-blue-500/20'
              }`}
            >
              {isForced ? (
                <ShieldAlert className="w-5 h-5" />
              ) : (
                <KeyRound className="w-5 h-5" />
              )}
            </div>
            <div>
              <h3 className="text-base font-bold text-slate-800">
                {isForced ? 'Yêu cầu đổi mật khẩu' : 'Đổi mật khẩu tài khoản'}
              </h3>
              <p className="text-xs text-slate-500 mt-0.5 leading-relaxed">
                {isForced
                  ? 'Tài khoản của bạn vừa được cấp mới hoặc đặt lại. Vui lòng thiết lập mật khẩu mới để tiếp tục sử dụng hệ thống.'
                  : 'Cập nhật mật khẩu định kỳ để nâng cao bảo mật.'}
              </p>
            </div>
          </div>

          {!isForced && (
            <button
              onClick={onClose}
              disabled={submitting}
              className="p-1.5 text-slate-400 hover:text-slate-600 hover:bg-slate-200/50 rounded-xl transition-colors cursor-pointer"
            >
              <X className="w-5 h-5" />
            </button>
          )}
        </div>

        {/* Body */}
        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          {/* Mật khẩu hiện tại */}
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
              Mật khẩu hiện tại <span className="text-rose-500">*</span>
            </label>
            <div className="relative">
              <input
                type={showCurrent ? 'text' : 'password'}
                required
                value={formData.currentPassword}
                onChange={(e) =>
                  setFormData({ ...formData, currentPassword: e.target.value })
                }
                placeholder="Nhập mật khẩu hiện tại"
                className="w-full pl-3.5 pr-10 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 transition-all font-mono"
              />
              <button
                type="button"
                onClick={() => setShowCurrent(!showCurrent)}
                className="absolute right-3 top-2.5 text-slate-400 hover:text-slate-600 cursor-pointer"
              >
                {showCurrent ? (
                  <EyeOff className="w-4 h-4" />
                ) : (
                  <Eye className="w-4 h-4" />
                )}
              </button>
            </div>
          </div>

          {/* Mật khẩu mới */}
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
              Mật khẩu mới <span className="text-rose-500">*</span>
            </label>
            <div className="relative">
              <input
                type={showNew ? 'text' : 'password'}
                required
                value={formData.newPassword}
                onChange={(e) =>
                  setFormData({ ...formData, newPassword: e.target.value })
                }
                placeholder="Tối thiểu 8 ký tự"
                className="w-full pl-3.5 pr-10 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 transition-all font-mono"
              />
              <button
                type="button"
                onClick={() => setShowNew(!showNew)}
                className="absolute right-3 top-2.5 text-slate-400 hover:text-slate-600 cursor-pointer"
              >
                {showNew ? (
                  <EyeOff className="w-4 h-4" />
                ) : (
                  <Eye className="w-4 h-4" />
                )}
              </button>
            </div>
          </div>

          {/* Quy tắc bảo mật */}
          <div className="bg-slate-50 rounded-2xl p-3 border border-slate-100 space-y-1.5 text-xs">
            <p className="font-semibold text-slate-700 text-[11px] uppercase tracking-wider mb-1">
              Yêu cầu mật khẩu mạnh:
            </p>
            <div className="grid grid-cols-2 gap-1.5">
              <div
                className={`flex items-center gap-1.5 ${
                  hasMinLength ? 'text-emerald-600 font-medium' : 'text-slate-400'
                }`}
              >
                <Check
                  className={`w-3.5 h-3.5 ${
                    hasMinLength ? 'opacity-100' : 'opacity-30'
                  }`}
                />
                <span>Tối thiểu 8 ký tự</span>
              </div>
              <div
                className={`flex items-center gap-1.5 ${
                  hasUppercase ? 'text-emerald-600 font-medium' : 'text-slate-400'
                }`}
              >
                <Check
                  className={`w-3.5 h-3.5 ${
                    hasUppercase ? 'opacity-100' : 'opacity-30'
                  }`}
                />
                <span>Có chữ in hoa (A-Z)</span>
              </div>
              <div
                className={`flex items-center gap-1.5 ${
                  hasLowercase ? 'text-emerald-600 font-medium' : 'text-slate-400'
                }`}
              >
                <Check
                  className={`w-3.5 h-3.5 ${
                    hasLowercase ? 'opacity-100' : 'opacity-30'
                  }`}
                />
                <span>Có chữ thường (a-z)</span>
              </div>
              <div
                className={`flex items-center gap-1.5 ${
                  hasNumber ? 'text-emerald-600 font-medium' : 'text-slate-400'
                }`}
              >
                <Check
                  className={`w-3.5 h-3.5 ${
                    hasNumber ? 'opacity-100' : 'opacity-30'
                  }`}
                />
                <span>Có chữ số (0-9)</span>
              </div>
            </div>
          </div>

          {/* Xác nhận mật khẩu mới */}
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
              Xác nhận mật khẩu mới <span className="text-rose-500">*</span>
            </label>
            <div className="relative">
              <input
                type={showConfirm ? 'text' : 'password'}
                required
                value={formData.confirmNewPassword}
                onChange={(e) =>
                  setFormData({
                    ...formData,
                    confirmNewPassword: e.target.value,
                  })
                }
                placeholder="Nhập lại mật khẩu mới"
                className="w-full pl-3.5 pr-10 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 transition-all font-mono"
              />
              <button
                type="button"
                onClick={() => setShowConfirm(!showConfirm)}
                className="absolute right-3 top-2.5 text-slate-400 hover:text-slate-600 cursor-pointer"
              >
                {showConfirm ? (
                  <EyeOff className="w-4 h-4" />
                ) : (
                  <Eye className="w-4 h-4" />
                )}
              </button>
            </div>
            {formData.confirmNewPassword && !isMatch && (
              <p className="text-xs text-rose-500 mt-1">
                Mật khẩu xác nhận chưa khớp.
              </p>
            )}
          </div>

          {/* Footer Action */}
          <div className="pt-2 flex items-center justify-end gap-3">
            {!isForced && (
              <button
                type="button"
                onClick={onClose}
                disabled={submitting}
                className="px-4 py-2.5 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
              >
                Hủy bỏ
              </button>
            )}
            <button
              type="submit"
              disabled={submitting || !isFormValid}
              className={`w-full sm:w-auto px-6 py-2.5 text-white font-bold text-sm rounded-xl shadow-md transition-all flex items-center justify-center gap-2 cursor-pointer ${
                isFormValid && !submitting
                  ? 'bg-blue-600 hover:bg-blue-700 shadow-blue-500/25'
                  : 'bg-slate-300 cursor-not-allowed shadow-none'
              }`}
            >
              {submitting ? (
                'Đang lưu...'
              ) : (
                <>
                  <span>Xác nhận đổi mật khẩu</span>
                  <ArrowRight className="w-4 h-4" />
                </>
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
