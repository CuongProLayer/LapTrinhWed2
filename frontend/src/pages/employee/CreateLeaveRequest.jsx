import React, { useState, useEffect } from 'react';
import { useNavigate, useLocation, useSearchParams } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { leaveApi } from '../../api/leaveApi';
import { Calculator, Upload, CheckCircle2, AlertCircle, FileText, X, Sparkles, Loader2 } from 'lucide-react';
import toast from 'react-hot-toast';

export const CreateLeaveRequest = () => {
  const { user } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();

  const [summary, setSummary] = useState(null);
  const [loadingSummary, setLoadingSummary] = useState(true);

  const [formData, setFormData] = useState({
    startDate: new Date().toISOString().split('T')[0],
    endDate: new Date().toISOString().split('T')[0],
    session: 'FullDay',
    reason: '',
    attachmentUrl: '',
  });

  // Tự động điền dữ liệu nếu được điều hướng từ Trợ lý Pikachu hoặc query params
  useEffect(() => {
    const stateData = location.state || {};
    const queryStartDate = searchParams.get('startDate');
    const queryEndDate = searchParams.get('endDate');
    const querySession = searchParams.get('session');
    const queryReason = searchParams.get('reason');

    const initStart = stateData.startDate || queryStartDate;
    const initEnd = stateData.endDate || queryEndDate;
    const initSession = stateData.session || querySession;
    const initReason = stateData.reason || stateData.suggestedReason || queryReason;

    if (initStart || initEnd || initSession || initReason) {
      setFormData((prev) => ({
        ...prev,
        startDate: initStart || prev.startDate,
        endDate: initEnd || initStart || prev.endDate,
        session: initSession || prev.session,
        reason: initReason || prev.reason,
      }));
    }
  }, [location.state, searchParams]);

  const [previewCalculation, setPreviewCalculation] = useState(null);
  const [calculating, setCalculating] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [uploadingFile, setUploadingFile] = useState(false);
  const [fileName, setFileName] = useState('');

  // Tải tóm tắt quỹ phép 12 ngày/năm trực tiếp từ Database
  useEffect(() => {
    const fetchSummary = async () => {
      if (!user?.id) return;
      setLoadingSummary(true);
      try {
        const res = await leaveApi.getEmployeeSummary(user.id);
        setSummary(res.data || res);
      } catch (err) {
        console.error('Lỗi khi tải tóm tắt quỹ phép:', err);
      } finally {
        setLoadingSummary(false);
      }
    };

    fetchSummary();
  }, [user?.id]);

  // Tự động tính ngày nghỉ thực tế và kiểm tra hạn mức khi đổi ngày hoặc ca nghỉ
  useEffect(() => {
    if (!formData.startDate || !formData.endDate) return;

    const timer = setTimeout(async () => {
      setCalculating(true);
      try {
        const res = await leaveApi.calculateDays({
          leaveTypeId: 1,
          userId: user?.id,
          startDate: formData.startDate,
          endDate: formData.endDate,
          session: formData.session,
        });
        setPreviewCalculation(res.data || res);
      } catch (err) {
        setPreviewCalculation(null);
      } finally {
        setCalculating(false);
      }
    }, 300);

    return () => clearTimeout(timer);
  }, [formData.startDate, formData.endDate, formData.session, user?.id]);

  const handleFileUpload = async (e) => {
    const file = e.target.files?.[0];
    if (!file) return;

    if (file.size > 5 * 1024 * 1024) {
      toast.error('Kích thước file không được vượt quá 5MB.');
      return;
    }

    setUploadingFile(true);
    try {
      const res = await leaveApi.uploadAttachment(file);
      const url = res.data?.fileUrl || res.fileUrl;
      setFormData((prev) => ({ ...prev, attachmentUrl: url }));
      setFileName(file.name);
      toast.success('Đã tải file minh chứng thành công!');
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi upload file minh chứng.');
    } finally {
      setUploadingFile(false);
    }
  };

  const handleQuickReason = (prefix) => {
    setFormData((prev) => {
      if (!prev.reason.trim()) {
        return { ...prev, reason: `${prefix}: ` };
      }
      if (prev.reason.includes(prefix)) {
        return prev;
      }
      return { ...prev, reason: `${prefix} - ${prev.reason}` };
    });
  };

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (!formData.reason || formData.reason.trim().length < 5) {
      toast.error('Lý do xin nghỉ không được để trống và phải có ít nhất 5 ký tự.');
      return;
    }

    if (previewCalculation) {
      if (!previewCalculation.canSubmit) {
        toast.error(previewCalculation.errorMessage || previewCalculation.message || 'Đơn nghỉ không hợp lệ. Vui lòng kiểm tra lại.');
        return;
      }
    }

    setSubmitting(true);
    try {
      await leaveApi.createRequest({
        userId: user.id,
        leaveTypeId: 1, // Quỹ chung mặc định
        startDate: formData.startDate,
        endDate: formData.endDate,
        session: formData.session,
        reason: formData.reason.trim(),
        attachmentUrl: formData.attachmentUrl,
      });

      toast.success('Tạo đơn xin nghỉ phép thành công!');
      navigate('/employee/my-requests');
    } catch (err) {
      const msg = err.response?.data?.message || err.response?.data?.errors?.[0] || 'Lỗi khi tạo đơn nghỉ phép.';
      toast.error(msg);
    } finally {
      setSubmitting(false);
    }
  };

  const stats = summary?.stats || {};
  const annualTotal = 12;
  const annualUsed = stats.annualUsed ?? stats.usedDays ?? 0;
  const annualPending = stats.annualPending ?? stats.pendingDays ?? 0;
  const annualRemaining = previewCalculation?.annualRemainingDays !== undefined
    ? previewCalculation.annualRemainingDays
    : (stats.annualRemaining ?? stats.remainingDays ?? Math.max(0, annualTotal - annualUsed - annualPending));

  const isSubmitDisabled =
    submitting ||
    calculating ||
    !formData.reason?.trim() ||
    formData.reason.trim().length < 5 ||
    !previewCalculation ||
    !previewCalculation.canSubmit ||
    annualRemaining <= 0;

  return (
    <div className="max-w-3xl mx-auto space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Tạo đơn xin nghỉ phép</h1>
        <p className="text-sm text-slate-500 mt-1">
          Hệ thống áp dụng 1 quỹ chung duy nhất (tối đa 12 ngày làm việc/năm), loại trừ Thứ 7/Chủ Nhật/Ngày lễ và tối đa 3 người nghỉ/ngày.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="bg-white rounded-3xl border border-slate-100 shadow-xs p-8 space-y-6">
        {/* Thẻ tóm tắt Quỹ ngày nghỉ năm duy nhất */}
        <div className="bg-gradient-to-br from-blue-50/90 via-indigo-50/70 to-slate-50 border border-blue-200/80 rounded-3xl p-5 shadow-xs space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
            <div className="flex items-center gap-3">
              <div className="w-12 h-12 rounded-2xl bg-blue-600 text-white flex flex-col items-center justify-center font-extrabold shadow-md shadow-blue-500/20 shrink-0">
                <span className="text-sm leading-none">12</span>
                <span className="text-[9px] uppercase tracking-wider font-semibold opacity-80 mt-0.5">Ngày/Năm</span>
              </div>
              <div>
                <span className="text-xs font-bold uppercase tracking-wider text-blue-900 block">
                  Quỹ ngày nghỉ năm {new Date(formData.startDate || Date.now()).getFullYear()}
                </span>
                <span className="text-xs text-slate-500">
                  Áp dụng chung cho mọi lý do nghỉ (ốm đau, việc gia đình, cá nhân...)
                </span>
              </div>
            </div>
            <div className="text-xs text-slate-600 bg-white/90 px-3 py-1.5 rounded-xl border border-blue-100 font-medium self-start sm:self-auto shrink-0 shadow-xs">
              Giới hạn tối đa <strong className="text-rose-600">3 người</strong> nghỉ/ngày
            </div>
          </div>

          <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 pt-2 border-t border-blue-200/50">
            <div className="bg-white/80 p-3 rounded-2xl border border-slate-100 shadow-xs text-center">
              <span className="text-[11px] font-semibold text-slate-400 uppercase tracking-wider block">Tổng quỹ</span>
              <span className="text-xl font-black text-slate-800 mt-0.5 block">{annualTotal} ngày</span>
            </div>
            <div className="bg-white/80 p-3 rounded-2xl border border-slate-100 shadow-xs text-center">
              <span className="text-[11px] font-semibold text-slate-400 uppercase tracking-wider block">Đã nghỉ</span>
              <span className="text-xl font-black text-blue-600 mt-0.5 block">{annualUsed} ngày</span>
            </div>
            <div className="bg-white/80 p-3 rounded-2xl border border-slate-100 shadow-xs text-center">
              <span className="text-[11px] font-semibold text-slate-400 uppercase tracking-wider block">Chờ duyệt</span>
              <span className="text-xl font-black text-amber-600 mt-0.5 block">{annualPending} ngày</span>
            </div>
            <div className="bg-white/80 p-3 rounded-2xl border border-blue-100 shadow-xs text-center bg-gradient-to-b from-white to-blue-50/50">
              <span className="text-[11px] font-bold text-indigo-700 uppercase tracking-wider block">Còn lại</span>
              <span className="text-xl font-black text-indigo-700 mt-0.5 block">{annualRemaining} ngày</span>
            </div>
          </div>
        </div>

        {/* Ngày bắt đầu - Ngày kết thúc - Ca nghỉ */}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              Từ ngày <span className="text-rose-500">*</span>
            </label>
            <input
              type="date"
              required
              value={formData.startDate}
              onChange={(e) => setFormData({ ...formData, startDate: e.target.value })}
              className="w-full px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              Đến ngày <span className="text-rose-500">*</span>
            </label>
            <input
              type="date"
              required
              value={formData.endDate}
              min={formData.startDate}
              max={previewCalculation?.maxAllowedEndDate || undefined}
              onChange={(e) => setFormData({ ...formData, endDate: e.target.value })}
              className="w-full px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              Ca nghỉ <span className="text-rose-500">*</span>
            </label>
            <select
              value={formData.session}
              onChange={(e) => setFormData({ ...formData, session: e.target.value })}
              className="w-full px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            >
              <option value="FullDay">Cả ngày (1.0 ngày/buổi)</option>
              <option value="Morning">Buổi sáng (0.5 ngày)</option>
              <option value="Afternoon">Buổi chiều (0.5 ngày)</option>
            </select>
          </div>
        </div>

        {/* Real-time preview calculation card */}
        {calculating ? (
          <div className="p-4 rounded-2xl bg-blue-50/70 border border-blue-100 flex items-center gap-3">
            <Calculator className="w-5 h-5 text-blue-600 shrink-0 animate-pulse" />
            <div className="flex-1 text-sm text-blue-700 font-medium">
              Đang kiểm tra và tính toán số ngày nghỉ thực tế từ Database...
            </div>
          </div>
        ) : previewCalculation ? (
          previewCalculation.isOverlapping ? (
            <div className="p-4 rounded-2xl bg-rose-50 border border-rose-200 flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-rose-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-rose-800">
                <p className="font-bold text-rose-900">
                  Trùng lịch với đơn nghỉ phép đã có!
                </p>
                <p className="text-xs text-rose-700 mt-1">
                  {previewCalculation.errorMessage || previewCalculation.message}
                </p>
                <p className="text-xs font-semibold text-rose-800 mt-1">
                  Vui lòng kiểm tra lại lịch sử đơn hoặc chọn khoảng ngày khác. Nút nộp đơn đã bị khóa.
                </p>
              </div>
            </div>
          ) : previewCalculation.isAnnualLimitExceeded ? (
            <div className="p-4 rounded-2xl bg-rose-50 border border-rose-200 flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-rose-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-rose-800">
                <p className="font-bold text-rose-900">
                  Vượt quá giới hạn quỹ nghỉ 12 ngày/năm!
                </p>
                <p className="text-xs text-rose-700 mt-1">
                  {previewCalculation.errorMessage || previewCalculation.message}
                </p>
                {previewCalculation.maxAllowedEndDate && (
                  <p className="text-xs text-rose-700 mt-1">
                    Gợi ý: Ngày kết thúc tối đa cho phép là <strong>{previewCalculation.maxAllowedEndDate}</strong>.
                  </p>
                )}
                <p className="text-xs font-semibold text-rose-800 mt-1">
                  Mỗi nhân sự chỉ được nghỉ tối đa 12 ngày làm việc trong 1 năm dương lịch. Nút nộp đơn đã bị khóa.
                </p>
              </div>
            </div>
          ) : previewCalculation.isDailyQuotaExceeded ? (
            <div className="p-4 rounded-2xl bg-rose-50 border border-rose-200 flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-rose-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-rose-800">
                <p className="font-bold text-rose-900">
                  Đã kín số lượng tối đa 3 người nghỉ trong cùng 1 ngày!
                </p>
                <p className="text-xs text-rose-700 mt-1">
                  {previewCalculation.errorMessage || previewCalculation.message}
                </p>
                {previewCalculation.fullDates && previewCalculation.fullDates.length > 0 && (
                  <ul className="list-disc list-inside text-xs text-rose-700 mt-1 space-y-0.5">
                    {previewCalculation.fullDates.map((fd, i) => (
                      <li key={i}>Ngày kín suất: <strong>{fd}</strong></li>
                    ))}
                  </ul>
                )}
                <p className="text-xs font-semibold text-rose-800 mt-1">
                  Vui lòng chọn khoảng ngày khác để nộp đơn. Nút nộp đơn đã bị khóa.
                </p>
              </div>
            </div>
          ) : previewCalculation.isOutOfBalance ? (
            <div className="p-4 rounded-2xl bg-rose-50 border border-rose-200 flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-rose-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-rose-800">
                <p className="font-bold text-rose-900">
                  Bạn đã sử dụng hết 12 ngày nghỉ trong năm nay (Còn lại: 0 ngày).
                </p>
                <p className="text-xs text-rose-700 mt-1">
                  Không thể gửi thêm đơn xin nghỉ phép. Nút nộp đơn đã bị khóa.
                </p>
              </div>
            </div>
          ) : previewCalculation.isExceedingBalance ? (
            <div className="p-4 rounded-2xl bg-rose-50 border border-rose-200 flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-rose-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-rose-800">
                <p className="font-bold text-rose-900">
                  Số ngày xin nghỉ vượt quá số ngày phép còn lại!
                </p>
                <p className="text-xs text-rose-700 mt-1">
                  Bạn đang chọn <strong>{previewCalculation.requestedDays}</strong> ngày làm việc, nhưng quỹ nghỉ năm chỉ còn <strong>{previewCalculation.availableDays}</strong> ngày.
                  {previewCalculation.maxAllowedEndDate && (
                    <span> Ngày kết thúc tối đa cho phép là <strong>{previewCalculation.maxAllowedEndDate}</strong>.</span>
                  )} Vui lòng giảm số ngày nghỉ để gửi đơn.
                </p>
              </div>
            </div>
          ) : previewCalculation.totalWorkingDays <= 0 ? (
            <div className="p-4 rounded-2xl bg-amber-50 border border-amber-200 flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-amber-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-amber-800">
                <p className="font-bold text-amber-900">
                  Khoảng thời gian không có ngày làm việc nào (0 ngày làm việc).
                </p>
                <p className="text-xs text-amber-700 mt-1">
                  Đã tự động loại trừ {previewCalculation.weekendDaysCount} ngày cuối tuần (T7, CN)
                  {previewCalculation.holidayDaysCount > 0 && (
                    <span> và {previewCalculation.holidayDaysCount} ngày lễ ({previewCalculation.holidaysEncountered?.join(', ')})</span>
                  )}. Vui lòng chọn lại khoảng ngày làm việc.
                </p>
              </div>
            </div>
          ) : (
            <div className="p-4 rounded-2xl bg-emerald-50 border border-emerald-200 flex items-start gap-3">
              <CheckCircle2 className="w-5 h-5 text-emerald-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-emerald-900">
                <p className="font-bold text-emerald-900">
                  Số ngày tính thực tế: <span className="text-lg text-emerald-700 font-extrabold">{previewCalculation.totalWorkingDays}</span> ngày làm việc
                </p>
                <p className="text-xs text-emerald-700 mt-1">
                  Đã tự động loại trừ {previewCalculation.weekendDaysCount} ngày cuối tuần (T7, CN)
                  {previewCalculation.holidayDaysCount > 0 && (
                    <span> và {previewCalculation.holidayDaysCount} ngày lễ ({previewCalculation.holidaysEncountered?.join(', ')})</span>
                  )}.
                </p>
                <p className="text-xs font-semibold text-emerald-800 mt-1.5 pt-1.5 border-t border-emerald-200">
                  {previewCalculation.message}
                </p>
              </div>
            </div>
          )
        ) : (
          <div className="p-4 rounded-2xl bg-slate-50 border border-slate-200 flex items-start gap-3">
            <Calculator className="w-5 h-5 text-slate-400 mt-0.5 shrink-0" />
            <div className="flex-1 text-sm text-slate-500">
              Vui lòng chọn khoảng ngày hợp lệ để xem trước số ngày nghỉ và kiểm tra quỹ phép.
            </div>
          </div>
        )}

        {/* Lý do xin nghỉ & Chip bấm nhanh */}
        <div>
          <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 mb-2">
            <label className="text-xs font-bold uppercase tracking-wider text-slate-600">
              Lý do xin nghỉ <span className="text-rose-500">*</span>
            </label>
            <div className="flex items-center gap-1.5 flex-wrap">
              <span className="text-[11px] text-slate-400 font-medium flex items-center gap-1">
                <Sparkles className="w-3 h-3 text-amber-500" /> Gợi ý nhanh:
              </span>
              {[
                'Nghỉ ốm đau',
                'Việc riêng gia đình',
                'Nghỉ phép cá nhân',
                'Khám chữa bệnh',
              ].map((chip) => (
                <button
                  key={chip}
                  type="button"
                  onClick={() => handleQuickReason(chip)}
                  className="px-2.5 py-1 text-xs font-semibold rounded-lg bg-slate-100 hover:bg-blue-50 hover:text-blue-700 text-slate-600 transition-colors border border-slate-200/60 cursor-pointer"
                >
                  {chip}
                </button>
              ))}
            </div>
          </div>

          <textarea
            required
            rows={3}
            value={formData.reason}
            onChange={(e) => setFormData({ ...formData, reason: e.target.value })}
            placeholder="Nhập rõ lý do xin nghỉ (ví dụ: Nghỉ ốm, Việc gia đình, Nghỉ phép cá nhân...) và người nhận bàn giao công việc..."
            className="w-full px-4 py-3 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
          />
          <p className="text-[11px] text-slate-400 mt-1">
            * Bắt buộc tối thiểu 5 ký tự để Quản lý và Admin/HR nắm rõ thông tin trước khi duyệt.
          </p>
        </div>

        {/* Đính kèm minh chứng */}
        <div>
          <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
            Đính kèm minh chứng nếu có (Ảnh / Giấy tờ y tế / PDF - Tối đa 5MB)
          </label>

          {formData.attachmentUrl ? (
            <div className="flex items-center justify-between p-3 bg-slate-50 border border-slate-200 rounded-xl">
              <div className="flex items-center gap-2 text-sm text-slate-700">
                <FileText className="w-4 h-4 text-blue-600" />
                <span className="font-medium truncate max-w-xs">{fileName || 'File đã đính kèm'}</span>
              </div>
              <button
                type="button"
                onClick={() => {
                  setFormData({ ...formData, attachmentUrl: '' });
                  setFileName('');
                }}
                className="text-slate-400 hover:text-rose-600 p-1 cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>
          ) : (
            <label className="flex flex-col items-center justify-center p-6 border-2 border-dashed border-slate-200 hover:border-blue-400 rounded-2xl bg-slate-50/50 hover:bg-blue-50/20 cursor-pointer transition-all">
              <Upload className="w-6 h-6 text-slate-400 mb-1" />
              <span className="text-xs font-semibold text-slate-600">
                {uploadingFile ? 'Đang tải file lên...' : 'Bấm để chọn file ảnh hoặc PDF'}
              </span>
              <input
                type="file"
                accept=".jpg,.jpeg,.png,.pdf"
                onChange={handleFileUpload}
                disabled={uploadingFile}
                className="hidden"
              />
            </label>
          )}
        </div>

        {/* Submit button with spinner & anti-double submit */}
        <div className="pt-4 flex items-center justify-end gap-3 border-t border-slate-100">
          <button
            type="button"
            onClick={() => navigate('/employee/dashboard')}
            className="px-5 py-2.5 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
          >
            Hủy bỏ
          </button>
          <button
            type="submit"
            disabled={isSubmitDisabled}
            className="px-6 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-md shadow-blue-500/20 flex items-center gap-2 transition-all disabled:opacity-50 disabled:cursor-not-allowed cursor-pointer"
          >
            {submitting && <Loader2 className="w-4 h-4 animate-spin" />}
            {submitting ? 'Đang gửi...' : 'Nộp đơn xin nghỉ'}
          </button>
        </div>
      </form>
    </div>
  );
};
