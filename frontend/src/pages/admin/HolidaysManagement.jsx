import React, { useState, useEffect } from 'react';
import { adminApi } from '../../api/reportApi';
import { TableSkeleton } from '../../components/common/LoadingSkeleton';
import { Modal } from '../../components/common/Modal';
import { ConfirmDialog } from '../../components/common/ConfirmDialog';
import { YearSelector } from '../../components/common/YearSelector';
import { EmptyState } from '../../components/common/EmptyState';
import { formatDate } from '../../utils/formatDate';
import { CalendarCheck, Plus, Pencil, Trash2, Loader2 } from 'lucide-react';
import toast from 'react-hot-toast';

export const HolidaysManagement = () => {
  const [holidays, setHolidays] = useState([]);
  const [selectedYear, setSelectedYear] = useState(new Date().getFullYear());
  const [loading, setLoading] = useState(true);

  // Modal State
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingHoliday, setEditingHoliday] = useState(null);
  const [formData, setFormData] = useState({
    name: '',
    date: new Date().toISOString().split('T')[0],
    year: new Date().getFullYear(),
    type: 'National',
    note: '',
  });
  const [saving, setSaving] = useState(false);

  // Delete State
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [deleting, setDeleting] = useState(false);

  useEffect(() => {
    fetchHolidays();
  }, [selectedYear]);

  const fetchHolidays = async () => {
    setLoading(true);
    try {
      const res = await adminApi.getHolidays(selectedYear ? { year: selectedYear } : undefined);
      setHolidays(res.data || res || []);
    } catch (err) {
      toast.error('Lỗi khi tải danh sách ngày lễ.');
    } finally {
      setLoading(false);
    }
  };

  const handleOpenAdd = () => {
    setEditingHoliday(null);
    setFormData({
      name: '',
      date: new Date().toISOString().split('T')[0],
      year: new Date().getFullYear(),
      type: 'National',
      note: '',
    });
    setIsModalOpen(true);
  };

  const handleOpenEdit = (h) => {
    setEditingHoliday(h);
    setFormData({
      name: h.name,
      date: new Date(h.date).toISOString().split('T')[0],
      year: h.year || new Date().getFullYear(),
      type: h.type || 'National',
      note: h.note || '',
    });
    setIsModalOpen(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      const payload = {
        name: formData.name.trim(),
        date: formData.date,
        year: Number(formData.year) || null,
        type: formData.type,
        note: formData.note.trim(),
        isActive: true,
      };

      if (editingHoliday) {
        await adminApi.updateHoliday(editingHoliday.id, payload);
        toast.success('Cập nhật ngày lễ thành công!');
      } else {
        await adminApi.createHoliday(payload);
        toast.success('Thêm ngày lễ mới thành công!');
      }

      setIsModalOpen(false);
      fetchHolidays();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi lưu ngày lễ.');
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await adminApi.deleteHoliday(deleteTarget.id);
      toast.success('Đã xóa ngày lễ!');
      setDeleteTarget(null);
      fetchHolidays();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Không thể xóa ngày lễ.');
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Quản lý Ngày lễ (Holidays)</h1>
          <p className="text-sm text-slate-500 mt-1">
            Các ngày lễ sẽ được hệ thống Backend tự động trừ khi nhân viên đăng ký nghỉ phép.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <YearSelector
            selectedYear={selectedYear}
            onChange={setSelectedYear}
            showAllOption={true}
            allLabel="Tất cả các năm"
          />
          <button
            onClick={handleOpenAdd}
            className="inline-flex items-center gap-2 px-5 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-md shadow-blue-500/20 transition-all cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            Thêm ngày lễ
          </button>
        </div>
      </div>

      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {loading ? (
          <div className="p-6">
            <TableSkeleton rows={4} cols={5} />
          </div>
        ) : holidays.length === 0 ? (
          <EmptyState
            icon={CalendarCheck}
            title="Chưa có ngày lễ nào"
            message={`Không có ngày lễ nào được thiết lập cho năm ${selectedYear || 'đã chọn'}.`}
            actionText="Thêm ngày lễ mới"
            onAction={handleOpenAdd}
          />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3.5 px-6 whitespace-nowrap">Tên ngày lễ</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Ngày diễn ra</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Áp dụng</th>
                  <th className="py-3.5 px-4 min-w-[200px]">Ghi chú</th>
                  <th className="py-3.5 px-6 text-right whitespace-nowrap">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {holidays.map((h) => (
                  <tr key={h.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-4 px-6 font-bold text-slate-800 whitespace-nowrap">{h.name}</td>
                    <td className="py-4 px-4 font-semibold text-blue-600 whitespace-nowrap">
                      {formatDate(h.date)}
                    </td>
                    <td className="py-4 px-4 text-xs font-semibold text-slate-600 whitespace-nowrap">
                      {h.year ? `Chỉ năm ${h.year}` : 'Hàng năm'}
                    </td>
                    <td className="py-4 px-4 text-xs text-slate-500">{h.note || 'N/A'}</td>
                    <td className="py-4 px-6 text-right space-x-2 whitespace-nowrap">
                      <button
                        onClick={() => handleOpenEdit(h)}
                        className="p-1.5 text-slate-400 hover:text-blue-600 hover:bg-blue-50 rounded-lg transition-colors cursor-pointer"
                        title="Chỉnh sửa"
                      >
                        <Pencil className="w-4 h-4" />
                      </button>
                      <button
                        onClick={() => setDeleteTarget(h)}
                        className="p-1.5 text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors cursor-pointer"
                        title="Xóa"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Modal Add / Edit */}
      <Modal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        title={editingHoliday ? 'Chỉnh sửa ngày lễ' : 'Thêm ngày lễ mới'}
      >
        <form onSubmit={handleSave} className="space-y-4">
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Tên ngày lễ <span className="text-rose-500">*</span>
            </label>
            <input
              type="text"
              required
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
              placeholder="VD: Ngày Quốc khánh"
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Ngày nghỉ <span className="text-rose-500">*</span>
              </label>
              <input
                type="date"
                required
                value={formData.date}
                onChange={(e) => setFormData({ ...formData, date: e.target.value })}
                className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
              />
            </div>

            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Năm áp dụng (Để trống = Hàng năm)
              </label>
              <input
                type="number"
                value={formData.year}
                onChange={(e) => setFormData({ ...formData, year: e.target.value })}
                placeholder="2026"
                className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Ghi chú
            </label>
            <textarea
              rows={2}
              value={formData.note}
              onChange={(e) => setFormData({ ...formData, note: e.target.value })}
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
            />
          </div>

          <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-100">
            <button
              type="button"
              onClick={() => setIsModalOpen(false)}
              className="px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={saving}
              className="inline-flex items-center gap-2 px-5 py-2 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl disabled:opacity-50 cursor-pointer shadow-xs"
            >
              {saving && <Loader2 className="w-4 h-4 animate-spin" />}
              {saving ? 'Đang lưu...' : 'Lưu ngày lễ'}
            </button>
          </div>
        </form>
      </Modal>

      {/* Confirm Delete */}
      <ConfirmDialog
        isOpen={!!deleteTarget}
        onClose={() => setDeleteTarget(null)}
        onConfirm={handleDelete}
        title="Xóa ngày lễ"
        message={`Bạn có chắc chắn muốn xóa ngày lễ "${deleteTarget?.name}"?`}
        confirmText="Xác nhận xóa"
        isDanger={true}
        loading={deleting}
      />
    </div>
  );
};
