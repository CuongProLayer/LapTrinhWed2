import React, { useState, useEffect } from 'react';
import { adminApi } from '../../api/reportApi';
import { TableSkeleton } from '../../components/common/LoadingSkeleton';
import { Modal } from '../../components/common/Modal';
import { FileSpreadsheet, Plus, Pencil, CheckCircle2, XCircle } from 'lucide-react';
import toast from 'react-hot-toast';

export const LeaveTypesManagement = () => {
  const [types, setTypes] = useState([]);
  const [loading, setLoading] = useState(true);

  // Modal
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingType, setEditingType] = useState(null);
  const [formData, setFormData] = useState({
    name: '',
    description: '',
    defaultDaysPerYear: 12,
    isCarryOverAllowed: false,
    requiresDocument: false,
  });
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    fetchTypes();
  }, []);

  const fetchTypes = async () => {
    setLoading(true);
    try {
      const res = await adminApi.getLeaveTypes();
      setTypes(res.data || res || []);
    } catch (err) {
      toast.error('Lỗi khi tải danh mục loại phép.');
    } finally {
      setLoading(false);
    }
  };

  const handleOpenAdd = () => {
    setEditingType(null);
    setFormData({
      name: '',
      description: '',
      defaultDaysPerYear: 12,
      isCarryOverAllowed: false,
      requiresDocument: false,
    });
    setIsModalOpen(true);
  };

  const handleOpenEdit = (t) => {
    setEditingType(t);
    setFormData({
      name: t.name,
      description: t.description || '',
      defaultDaysPerYear: t.defaultDaysPerYear ?? 0,
      isCarryOverAllowed: t.isCarryOverAllowed ?? false,
      requiresDocument: t.requiresDocument ?? false,
    });
    setIsModalOpen(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      const payload = {
        name: formData.name.trim(),
        description: formData.description.trim(),
        defaultDaysPerYear: Number(formData.defaultDaysPerYear),
        isCarryOverAllowed: formData.isCarryOverAllowed,
        requiresDocument: formData.requiresDocument,
        isActive: true,
      };

      if (editingType) {
        await adminApi.updateLeaveType(editingType.id, payload);
        toast.success('Cập nhật loại phép thành công!');
      } else {
        await adminApi.createLeaveType(payload);
        toast.success('Thêm loại phép mới thành công!');
      }

      setIsModalOpen(false);
      fetchTypes();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi lưu loại phép.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Quản lý Loại phép</h1>
          <p className="text-sm text-slate-500 mt-1">Cấu hình định mức số ngày phép mặc định và chính sách minh chứng y tế.</p>
        </div>

        <button
          onClick={handleOpenAdd}
          className="inline-flex items-center gap-2 px-5 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-md shadow-blue-500/20 transition-all cursor-pointer"
        >
          <Plus className="w-4 h-4" />
          Thêm loại phép
        </button>
      </div>

      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {loading ? (
          <div className="p-6">
            <TableSkeleton rows={4} cols={5} />
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3.5 px-6">Tên loại phép</th>
                  <th className="py-3.5 px-4">Số ngày mặc định/năm</th>
                  <th className="py-3.5 px-4">Chuyển tiếp năm sau</th>
                  <th className="py-3.5 px-4">Cần minh chứng</th>
                  <th className="py-3.5 px-4">Mô tả</th>
                  <th className="py-3.5 px-6 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {types.map((t) => (
                  <tr key={t.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-4 px-6 font-bold text-slate-800">{t.name}</td>
                    <td className="py-4 px-4 font-bold text-blue-600">{t.defaultDaysPerYear} ngày</td>
                    <td className="py-4 px-4">
                      {t.isCarryOverAllowed ? (
                        <span className="inline-flex items-center gap-1 text-xs text-emerald-600 font-semibold">
                          <CheckCircle2 className="w-4 h-4" /> Cho phép
                        </span>
                      ) : (
                        <span className="text-xs text-slate-400">Không</span>
                      )}
                    </td>
                    <td className="py-4 px-4">
                      {t.requiresDocument ? (
                        <span className="inline-flex items-center gap-1 text-xs text-amber-600 font-semibold">
                          <CheckCircle2 className="w-4 h-4" /> Bắt buộc
                        </span>
                      ) : (
                        <span className="text-xs text-slate-400">Không bắt buộc</span>
                      )}
                    </td>
                    <td className="py-4 px-4 text-xs text-slate-500 max-w-sm truncate">
                      {t.description || 'N/A'}
                    </td>
                    <td className="py-4 px-6 text-right">
                      <button
                        onClick={() => handleOpenEdit(t)}
                        className="p-1.5 text-slate-400 hover:text-blue-600 hover:bg-blue-50 rounded-lg transition-colors cursor-pointer"
                        title="Chỉnh sửa"
                      >
                        <Pencil className="w-4 h-4" />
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
        title={editingType ? 'Chỉnh sửa loại phép' : 'Thêm loại phép mới'}
      >
        <form onSubmit={handleSave} className="space-y-4">
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Tên loại phép <span className="text-rose-500">*</span>
            </label>
            <input
              type="text"
              required
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Số ngày phép cấp mặc định / năm
            </label>
            <input
              type="number"
              min="0"
              max="365"
              value={formData.defaultDaysPerYear}
              onChange={(e) => setFormData({ ...formData, defaultDaysPerYear: e.target.value })}
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div className="space-y-2 pt-1">
            <label className="flex items-center gap-2 cursor-pointer">
              <input
                type="checkbox"
                checked={formData.isCarryOverAllowed}
                onChange={(e) => setFormData({ ...formData, isCarryOverAllowed: e.target.checked })}
                className="w-4 h-4 text-blue-600 rounded-md focus:ring-blue-500"
              />
              <span className="text-xs font-semibold text-slate-700">
                Cho phép chuyển tiếp số ngày dư sang năm kế tiếp
              </span>
            </label>

            <label className="flex items-center gap-2 cursor-pointer">
              <input
                type="checkbox"
                checked={formData.requiresDocument}
                onChange={(e) => setFormData({ ...formData, requiresDocument: e.target.checked })}
                className="w-4 h-4 text-blue-600 rounded-md focus:ring-blue-500"
              />
              <span className="text-xs font-semibold text-slate-700">
                Bắt buộc đính kèm giấy tờ / chứng chỉ y tế khi làm đơn
              </span>
            </label>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Mô tả chi tiết
            </label>
            <textarea
              rows={3}
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-100">
            <button
              type="button"
              onClick={() => setIsModalOpen(false)}
              className="px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={saving}
              className="px-5 py-2 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl disabled:opacity-50"
            >
              {saving ? 'Đang lưu...' : 'Lưu loại phép'}
            </button>
          </div>
        </form>
      </Modal>
    </div>
  );
};
