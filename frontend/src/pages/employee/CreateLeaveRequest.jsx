import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { leaveApi } from '../../api/leaveApi';
import { CalendarPlus, Calculator, Upload, CheckCircle2, AlertCircle, FileText, X } from 'lucide-react';
import toast from 'react-hot-toast';

export const CreateLeaveRequest = () => {
  const { user } = useAuth();
  const navigate = useNavigate();

  const [leaveTypes, setLeaveTypes] = useState([]);
  const [leaveBalances, setLeaveBalances] = useState([]);
  const [loadingInitial, setLoadingInitial] = useState(true);

  const [formData, setFormData] = useState({
    leaveTypeId: 1,
    startDate: new Date().toISOString().split('T')[0],
    endDate: new Date().toISOString().split('T')[0],
    session: 'FullDay',
    reason: '',
    attachmentUrl: '',
  });

  const [previewCalculation, setPreviewCalculation] = useState(null);
  const [calculating, setCalculating] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [uploadingFile, setUploadingFile] = useState(false);
  const [fileName, setFileName] = useState('');

  // Tải danh mục loại phép và số dư phép của nhân viên
  useEffect(() => {
    const fetchData = async () => {
      setLoadingInitial(true);
      try {
        const currentYear = new Date().getFullYear();
        const [typesRes, balancesRes] = await Promise.all([
          leaveApi.getLeaveTypes(),
          leaveApi.getLeaveBalances({ userId: user?.id, year: currentYear }),
        ]);

        const types = Array.isArray(typesRes) ? typesRes : (typesRes?.data || []);
        const balances = Array.isArray(balancesRes) ? balancesRes : (balancesRes?.data || []);

        setLeaveTypes(types);
        setLeaveBalances(balances);

        if (types.length > 0) {
          setFormData((prev) => ({ ...prev, leaveTypeId: types[0].id }));
        }
      } catch (err) {
        console.error('Lỗi khi tải danh mục phép hoặc quỹ phép:', err);
      } finally {
        setLoadingInitial(false);
      }
    };

    fetchData();
  }, [user?.id]);

  // Tự động tính ngày nghỉ thực tế và kiểm tra hạn mức khi đổi loại phép, ngày hoặc ca nghỉ
  useEffect(() => {
    if (!formData.startDate || !formData.endDate || !formData.leaveTypeId) return;

    const timer = setTimeout(async () => {
      setCalculating(true);
      try {
        const res = await leaveApi.calculateDays({
          leaveTypeId: Number(formData.leaveTypeId),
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
  }, [formData.leaveTypeId, formData.startDate, formData.endDate, formData.session, user?.id]);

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

  const handleSubmit = async (e) => {
    e.preventDefault();

    if (!formData.reason || formData.reason.trim().length < 5) {
      toast.error('Lý do nghỉ phải có ít nhất 5 ký tự.');
      return;
    }

    if (previewCalculation) {
      if (previewCalculation.totalWorkingDays <= 0) {
        toast.error('Khoảng thời gian đã chọn không có ngày làm việc nào (rơi vào T7, CN hoặc Ngày lễ).');
        return;
      }
      if (previewCalculation.isOutOfBalance) {
        toast.error('Bạn đã hết ngày nghỉ cho loại phép này. Không thể gửi đơn.');
        return;
      }
      if (previewCalculation.isExceedingBalance) {
        toast.error(`Số ngày xin nghỉ (${previewCalculation.requestedDays} ngày) vượt quá số ngày phép còn lại (${previewCalculation.availableDays} ngày).`);
        return;
      }
    }

    setSubmitting(true);
    try {
      await leaveApi.createRequest({
        userId: user.id,
        leaveTypeId: Number(formData.leaveTypeId),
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

  const isSubmitDisabled =
    submitting ||
    calculating ||
    !formData.reason?.trim() ||
    !previewCalculation ||
    previewCalculation.totalWorkingDays <= 0 ||
    previewCalculation.isOutOfBalance ||
    previewCalculation.isExceedingBalance;

  return (
    <div className="max-w-3xl mx-auto space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Tạo đơn xin nghỉ phép</h1>
        <p className="text-sm text-slate-500 mt-1">
          Hệ thống sẽ tự động tính toán số ngày nghỉ làm việc thực tế, kiểm soát quỹ phép và loại trừ Thứ 7, Chủ Nhật, ngày lễ.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="bg-white rounded-3xl border border-slate-100 shadow-xs p-8 space-y-6">
        {/* Loại phép */}
        <div>
          <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
            Loại nghỉ phép
          </label>
          <select
            value={formData.leaveTypeId}
            onChange={(e) => setFormData({ ...formData, leaveTypeId: e.target.value })}
            className="w-full px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
          >
            {leaveTypes.map((t) => {
              const bal = leaveBalances.find((b) => b.leaveTypeId === t.id);
              let label = t.name;
              if (t.defaultDaysPerYear > 0) {
                const total = bal ? bal.totalDays : t.defaultDaysPerYear;
                const remaining = bal ? bal.remainingDays : t.defaultDaysPerYear;
                if (remaining <= 0) {
                  label = `${t.name} (Đã hết phép - 0 ngày)`;
                } else {
                  label = `${t.name} (Còn lại: ${remaining} / ${total} ngày)`;
                }
              } else {
                label = `${t.name} (Không giới hạn quỹ phép)`;
              }

              return (
                <option key={t.id} value={t.id}>
                  {label}
                </option>
              );
            })}
          </select>
        </div>

        {/* Ngày bắt đầu - Ngày kết thúc - Ca nghỉ */}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              Từ ngày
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
              Đến ngày
            </label>
            <input
              type="date"
              required
              value={formData.endDate}
              min={formData.startDate}
              max={
                previewCalculation?.isLimitedType && previewCalculation?.maxAllowedEndDate
                  ? previewCalculation.maxAllowedEndDate
                  : undefined
              }
              onChange={(e) => setFormData({ ...formData, endDate: e.target.value })}
              className="w-full px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              Ca nghỉ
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
              Đang kiểm tra và tính toán số ngày nghỉ thực tế...
            </div>
          </div>
        ) : previewCalculation ? (
          previewCalculation.isOutOfBalance ? (
            <div className="p-4 rounded-2xl bg-rose-50 border border-rose-200 flex items-start gap-3">
              <AlertCircle className="w-5 h-5 text-rose-600 mt-0.5 shrink-0" />
              <div className="flex-1 text-sm text-rose-800">
                <p className="font-bold text-rose-900">
                  Bạn đã sử dụng hết quỹ phép cho loại nghỉ này (Còn lại: 0 ngày).
                </p>
                <p className="text-xs text-rose-700 mt-1">
                  Vui lòng chọn loại nghỉ khác (ví dụ: Nghỉ không lương) nếu bạn cần xin nghỉ thêm. Nút nộp đơn đã bị khóa.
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
                  Bạn đang chọn <strong>{previewCalculation.requestedDays}</strong> ngày làm việc, nhưng quỹ phép chỉ còn <strong>{previewCalculation.availableDays}</strong> ngày.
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
                  Số ngày phép tính thực tế: <span className="text-lg text-emerald-700 font-extrabold">{previewCalculation.totalWorkingDays}</span> ngày làm việc
                </p>
                <p className="text-xs text-emerald-700 mt-1">
                  Đã tự động loại trừ {previewCalculation.weekendDaysCount} ngày cuối tuần (T7, CN)
                  {previewCalculation.holidayDaysCount > 0 && (
                    <span> và {previewCalculation.holidayDaysCount} ngày lễ ({previewCalculation.holidaysEncountered?.join(', ')})</span>
                  )}.
                </p>
                {previewCalculation.isLimitedType ? (
                  <p className="text-xs font-semibold text-emerald-800 mt-1.5 pt-1.5 border-t border-emerald-200">
                    Quỹ phép hiện có: {previewCalculation.availableDays} ngày | Còn lại sau khi gửi đơn: <span className="underline font-bold">{previewCalculation.remainingAfterRequest} ngày</span>
                  </p>
                ) : (
                  <p className="text-xs font-medium text-emerald-800 mt-1">
                    Loại phép này không giới hạn hạn mức số ngày nghỉ.
                  </p>
                )}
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

        {/* Lý do nghỉ */}
        <div>
          <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
            Lý do xin nghỉ <span className="text-rose-500">*</span>
          </label>
          <textarea
            required
            rows={3}
            value={formData.reason}
            onChange={(e) => setFormData({ ...formData, reason: e.target.value })}
            placeholder="Nêu rõ lý do xin nghỉ và kế hoạch bàn giao công việc..."
            className="w-full px-4 py-3 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
          />
        </div>

        {/* Đính kèm minh chứng */}
        <div>
          <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
            Đính kèm minh chứng (Ảnh / Giấy tờ y tế / PDF - Tối đa 5MB)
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
                className="text-slate-400 hover:text-rose-600 p-1"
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

        {/* Submit button */}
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
            {submitting ? 'Đang gửi...' : 'Nộp đơn xin nghỉ'}
          </button>
        </div>
      </form>
    </div>
  );
};
