import React, { useState, useEffect } from 'react';
import { adminApi } from '../../api/reportApi';
import { TableSkeleton } from '../../components/common/LoadingSkeleton';
import { Modal } from '../../components/common/Modal';
import { ConfirmModal } from '../../components/common/ConfirmModal';
import { EmptyState } from '../../components/common/EmptyState';
import { Building2, Plus, Pencil, Users, Lock, Unlock, ShieldCheck, Loader2 } from 'lucide-react';
import toast from 'react-hot-toast';

export const DepartmentsManagement = () => {
  const [departments, setDepartments] = useState([]);
  const [managers, setManagers] = useState([]);
  const [loading, setLoading] = useState(true);

  // Modal Add / Edit
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingDept, setEditingDept] = useState(null);
  const [formData, setFormData] = useState({
    name: '',
    code: '',
    description: '',
    managerId: '',
  });
  const [saving, setSaving] = useState(false);

  // Deactivate Target Modal State (No window.confirm!)
  const [deactivateTarget, setDeactivateTarget] = useState(null);
  const [deactivating, setDeactivating] = useState(false);

  useEffect(() => {
    fetchData();
  }, []);

  const fetchData = async () => {
    setLoading(true);
    try {
      const [deptRes, userRes] = await Promise.all([
        adminApi.getDepartments(),
        adminApi.getUsers({ pageSize: 50 }),
      ]);
      setDepartments(deptRes.data || deptRes || []);
      const allUsers = userRes.items || userRes.data || [];
      setManagers(allUsers.filter((u) => u.role === 'Manager' || u.role === 'Admin'));
    } catch (err) {
      toast.error('Lỗi khi tải thông tin phòng ban.');
    } finally {
      setLoading(false);
    }
  };

  const handleOpenAdd = () => {
    setEditingDept(null);
    setFormData({ name: '', code: '', description: '', managerId: '' });
    setIsModalOpen(true);
  };

  const handleOpenEdit = (d) => {
    setEditingDept(d);
    setFormData({
      name: d.name,
      code: d.code || '',
      description: d.description || '',
      managerId: d.managerId || '',
    });
    setIsModalOpen(true);
  };

  const handleConfirmDeactivate = async () => {
    if (!deactivateTarget) return;
    setDeactivating(true);
    try {
      await adminApi.deleteDepartment(deactivateTarget.id);
      toast.success(`Đã vô hiệu hóa phòng ban "${deactivateTarget.name}"!`);
      setDeactivateTarget(null);
      fetchData();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Không thể vô hiệu hóa phòng ban.');
    } finally {
      setDeactivating(false);
    }
  };

  const handleRestoreDept = async (d) => {
    try {
      await adminApi.restoreDepartment(d.id);
      toast.success(`Đã khôi phục phòng ban ${d.name}!`);
      fetchData();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi khôi phục phòng ban.');
    }
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      const payload = {
        name: formData.name.trim(),
        code: formData.code.trim().toUpperCase(),
        description: formData.description.trim(),
        managerId: formData.managerId ? Number(formData.managerId) : null,
        isActive: true,
      };

      if (editingDept) {
        await adminApi.updateDepartment(editingDept.id, payload);
        toast.success('Cập nhật phòng ban thành công!');
      } else {
        await adminApi.createDepartment(payload);
        toast.success('Thêm phòng ban mới thành công!');
      }

      setIsModalOpen(false);
      fetchData();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi lưu phòng ban.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Quản lý Phòng ban</h1>
          <p className="text-sm text-slate-500 mt-1">Danh mục cơ cấu phòng ban và phân công Trưởng phòng phụ trách.</p>
        </div>

        <button
          onClick={handleOpenAdd}
          className="inline-flex items-center gap-2 px-5 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-md shadow-blue-500/20 transition-all cursor-pointer"
        >
          <Plus className="w-4 h-4" />
          Thêm phòng ban
        </button>
      </div>

      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {loading ? (
          <div className="p-6">
            <TableSkeleton rows={3} cols={5} />
          </div>
        ) : departments.length === 0 ? (
          <EmptyState
            icon={Building2}
            title="Chưa có phòng ban nào"
            message="Hiện chưa có dữ liệu phòng ban nào trong hệ thống."
            actionText="Thêm phòng ban đầu tiên"
            onAction={handleOpenAdd}
          />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3.5 px-6 whitespace-nowrap">Mã phòng ban</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Tên phòng ban</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Trưởng phòng</th>
                  <th className="py-3.5 px-4 min-w-[200px]">Mô tả</th>
                  <th className="py-3.5 px-4 whitespace-nowrap">Trạng thái</th>
                  <th className="py-3.5 px-6 text-right whitespace-nowrap">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {departments.map((d) => (
                  <tr key={d.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-4 px-6 font-mono font-bold text-blue-600 whitespace-nowrap">{d.code || 'N/A'}</td>
                    <td className="py-4 px-4 font-bold text-slate-800 whitespace-nowrap">{d.name}</td>
                    <td className="py-4 px-4 font-semibold text-slate-700 whitespace-nowrap">
                      {d.managerName || (d.manager ? d.manager.fullName : 'Chưa phân công')}
                    </td>
                    <td className="py-4 px-4 text-xs text-slate-500 max-w-sm truncate">
                      {d.description || 'Không có mô tả'}
                    </td>
                    <td className="py-4 px-4 whitespace-nowrap">
                      {d.isActive ? (
                        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-50 text-emerald-700 border border-emerald-200">
                          <span className="w-1.5 h-1.5 rounded-full bg-emerald-500"></span>
                          Đang hoạt động
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-slate-100 text-slate-600 border border-slate-200">
                          <span className="w-1.5 h-1.5 rounded-full bg-slate-400"></span>
                          Đã vô hiệu
                        </span>
                      )}
                    </td>
                    <td className="py-4 px-6 text-right space-x-2 whitespace-nowrap">
                      <button
                        onClick={() => handleOpenEdit(d)}
                        className="p-1.5 text-slate-400 hover:text-blue-600 hover:bg-blue-50 rounded-lg transition-colors cursor-pointer"
                        title="Chỉnh sửa"
                      >
                        <Pencil className="w-4 h-4" />
                      </button>

                      {d.isActive ? (
                        <button
                          onClick={() => setDeactivateTarget(d)}
                          className="p-1.5 text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors cursor-pointer"
                          title="Vô hiệu hóa"
                        >
                          <Lock className="w-4 h-4" />
                        </button>
                      ) : (
                        <button
                          onClick={() => handleRestoreDept(d)}
                          className="p-1.5 text-slate-400 hover:text-emerald-600 hover:bg-emerald-50 rounded-lg transition-colors cursor-pointer"
                          title="Khôi phục"
                        >
                          <Unlock className="w-4 h-4" />
                        </button>
                      )}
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
        title={editingDept ? 'Chỉnh sửa phòng ban' : 'Thêm phòng ban mới'}
      >
        <form onSubmit={handleSave} className="space-y-4">
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Tên phòng ban <span className="text-rose-500">*</span>
            </label>
            <input
              type="text"
              required
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
              placeholder="VD: Phòng Công nghệ Thông tin"
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Mã phòng ban <span className="text-rose-500">*</span>
              </label>
              <input
                type="text"
                required
                value={formData.code}
                onChange={(e) => setFormData({ ...formData, code: e.target.value })}
                placeholder="VD: IT"
                className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm font-mono uppercase focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
              />
            </div>

            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Trưởng phòng
              </label>
              <select
                value={formData.managerId}
                onChange={(e) => setFormData({ ...formData, managerId: e.target.value })}
                className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
              >
                <option value="">-- Chưa phân công --</option>
                {managers.map((m) => (
                  <option key={m.id} value={m.id}>
                    {m.fullName} ({m.role})
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Mô tả nhiệm vụ
            </label>
            <textarea
              rows={3}
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
              placeholder="Mô tả chức năng, nhiệm vụ phòng ban..."
              className="w-full px-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600 font-medium"
            />
          </div>

          <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-100">
            <button
              type="button"
              onClick={() => setIsModalOpen(false)}
              className="px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={saving}
              className="inline-flex items-center gap-2 px-5 py-2 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl transition-all disabled:opacity-50 cursor-pointer shadow-xs"
            >
              {saving && <Loader2 className="w-4 h-4 animate-spin" />}
              {saving ? 'Đang lưu...' : 'Lưu phòng ban'}
            </button>
          </div>
        </form>
      </Modal>

      {/* Confirm Deactivate Modal (Replaces window.confirm completely) */}
      <ConfirmModal
        isOpen={!!deactivateTarget}
        onClose={() => setDeactivateTarget(null)}
        onConfirm={handleConfirmDeactivate}
        title="Vô hiệu hóa phòng ban"
        message={`Bạn có chắc chắn muốn vô hiệu hóa phòng ban "${deactivateTarget?.name}"? Hệ thống sử dụng cơ chế xóa mềm (Soft Delete) nên toàn bộ lịch sử báo cáo và dữ liệu nhân sự vẫn được bảo toàn nguyên vẹn.`}
        confirmText="Vô hiệu hóa"
        variant="danger"
        isLoading={deactivating}
      />
    </div>
  );
};
