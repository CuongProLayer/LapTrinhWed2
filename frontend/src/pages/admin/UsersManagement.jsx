import React, { useState, useEffect } from 'react';
import { adminApi } from '../../api/reportApi';
import { TableSkeleton } from '../../components/common/LoadingSkeleton';
import { Modal } from '../../components/common/Modal';
import { ConfirmDialog } from '../../components/common/ConfirmDialog';
import {
  UserPlus,
  Pencil,
  Trash2,
  Search,
  Mail,
  Shield,
  Building2,
  Eye,
  EyeOff,
  KeyRound,
  Copy,
  Check,
  ShieldCheck,
  Lock,
  Unlock,
  Filter,
} from 'lucide-react';
import toast from 'react-hot-toast';

export const UsersManagement = () => {
  const [users, setUsers] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [totalCount, setTotalCount] = useState(0);
  const [statusFilter, setStatusFilter] = useState('all');

  // Modal State
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingUser, setEditingUser] = useState(null);
  const [showPassword, setShowPassword] = useState(false);
  const [formData, setFormData] = useState({
    fullName: '',
    email: '',
    password: '',
    role: 'Employee',
    departmentId: '',
    leaveDays: 12,
  });
  const [saving, setSaving] = useState(false);

  // Success Created Modal State
  const [createdAccount, setCreatedAccount] = useState(null);
  const [copied, setCopied] = useState(false);

  // Delete State
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [deleting, setDeleting] = useState(false);

  // Reset Password State
  const [resetTarget, setResetTarget] = useState(null);
  const [isResetModalOpen, setIsResetModalOpen] = useState(false);
  const [resetFormData, setResetFormData] = useState({
    newPassword: '',
    mustChangePassword: true,
  });
  const [showResetPassword, setShowResetPassword] = useState(false);
  const [resetting, setResetting] = useState(false);
  const [resetSuccessData, setResetSuccessData] = useState(null);
  const [resetCopied, setResetCopied] = useState(false);

  useEffect(() => {
    fetchUsers();
    fetchDepartments();
  }, [page, pageSize, statusFilter]);

  const fetchUsers = async () => {
    setLoading(true);
    try {
      const params = { pageNumber: page, pageSize };
      if (searchTerm.trim()) params.searchTerm = searchTerm.trim();
      if (statusFilter === 'active') params.isActive = true;
      if (statusFilter === 'inactive') params.isActive = false;

      const res = await adminApi.getUsers(params);
      setUsers(res.items || res.data || []);
      setTotalCount(res.totalCount || 0);
    } catch (err) {
      toast.error('Lỗi khi tải danh sách nhân sự.');
    } finally {
      setLoading(false);
    }
  };

  const fetchDepartments = async () => {
    try {
      const res = await adminApi.getDepartments();
      setDepartments(res.data || res || []);
    } catch (e) {
      // Ignore
    }
  };

  const handleOpenAdd = () => {
    setEditingUser(null);
    setShowPassword(false);
    setFormData({
      fullName: '',
      email: '',
      password: '',
      role: 'Employee',
      departmentId: departments[0]?.id || '',
      leaveDays: 12,
    });
    setIsModalOpen(true);
  };

  const handleOpenEdit = (u) => {
    setEditingUser(u);
    setShowPassword(false);
    setFormData({
      fullName: u.fullName,
      email: u.email,
      password: '',
      role: u.role,
      departmentId: u.departmentId || '',
      leaveDays: u.leaveDays ?? 12,
    });
    setIsModalOpen(true);
  };

  const generateRandomPassword = () => {
    const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789';
    let randomPart = '';
    for (let i = 0; i < 4; i++) {
      randomPart += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    const newPass = `Emp@${randomPart}`;
    setFormData((prev) => ({ ...prev, password: newPass }));
    setShowPassword(true);
    toast.success(`Đã tạo mật khẩu ngẫu nhiên: ${newPass}`);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      const selectedDept = departments.find((d) => d.id === Number(formData.departmentId));
      const payload = {
        fullName: formData.fullName.trim(),
        email: formData.email.trim(),
        role: formData.role,
        departmentId: formData.departmentId ? Number(formData.departmentId) : null,
        department: selectedDept ? selectedDept.name : 'Chưa phân bổ',
        leaveDays: Number(formData.leaveDays),
      };

      if (formData.password) {
        payload.password = formData.password.trim();
      }

      if (editingUser) {
        await adminApi.updateUser(editingUser.id, payload);
        toast.success('Cập nhật thông tin nhân viên thành công!');
        setIsModalOpen(false);
        fetchUsers();
      } else {
        if (!formData.password || formData.password.trim().length < 6) {
          toast.error('Mật khẩu khởi tạo bắt buộc và phải có ít nhất 6 ký tự.');
          setSaving(false);
          return;
        }

        await adminApi.createUser(payload);
        toast.success('Thêm nhân viên mới thành công!');
        setIsModalOpen(false);
        fetchUsers();

        // Mở popup hiển thị thông tin đăng nhập vừa cấp để Admin copy gửi nhân viên
        setCreatedAccount({
          fullName: payload.fullName,
          email: payload.email,
          password: payload.password,
          role: payload.role,
          department: payload.department,
        });
      }
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi lưu thông tin nhân viên.');
    } finally {
      setSaving(false);
    }
  };

  const handleCopyCredentials = () => {
    if (!createdAccount) return;
    const text = `Thông tin đăng nhập HRM Online:\n- Họ tên: ${createdAccount.fullName}\n- Email: ${createdAccount.email}\n- Mật khẩu: ${createdAccount.password}\n- Vai trò: ${createdAccount.role}\n- Đường dẫn: http://localhost:5173`;
    navigator.clipboard.writeText(text);
    setCopied(true);
    toast.success('Đã sao chép thông tin tài khoản vào bộ nhớ tạm!');
    setTimeout(() => setCopied(false), 3000);
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    try {
      await adminApi.deleteUser(deleteTarget.id);
      toast.success(`Đã vô hiệu hóa tài khoản của nhân sự ${deleteTarget.fullName}!`);
      setDeleteTarget(null);
      fetchUsers();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Không thể vô hiệu hóa tài khoản.');
    } finally {
      setDeleting(false);
    }
  };

  const handleRestoreUser = async (u) => {
    try {
      await adminApi.restoreUser(u.id);
      toast.success(`Đã khôi phục tài khoản của nhân sự ${u.fullName}!`);
      fetchUsers();
    } catch (err) {
      toast.error(err.response?.data?.message || 'Lỗi khi khôi phục tài khoản.');
    }
  };

  const generateStrongPassword = () => {
    const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
    const lower = 'abcdefghijkmnpqrstuvwxyz';
    const nums = '23456789';
    const specials = '@#$!';
    let pass = '';
    pass += chars.charAt(Math.floor(Math.random() * chars.length));
    pass += lower.charAt(Math.floor(Math.random() * lower.length));
    pass += lower.charAt(Math.floor(Math.random() * lower.length));
    pass += nums.charAt(Math.floor(Math.random() * nums.length));
    pass += nums.charAt(Math.floor(Math.random() * nums.length));
    pass += specials.charAt(Math.floor(Math.random() * specials.length));
    const all = chars + lower + nums + specials;
    for (let i = 0; i < 4; i++) {
      pass += all.charAt(Math.floor(Math.random() * all.length));
    }
    return pass;
  };

  const handleOpenResetPassword = (u) => {
    setResetTarget(u);
    const pass = generateStrongPassword();
    setResetFormData({
      newPassword: pass,
      mustChangePassword: true,
    });
    setShowResetPassword(true);
    setIsResetModalOpen(true);
  };

  const handleSaveResetPassword = async (e) => {
    e.preventDefault();
    if (!resetTarget || !resetFormData.newPassword) return;

    if (resetFormData.newPassword.length < 8) {
      toast.error('Mật khẩu mới phải có ít nhất 8 ký tự.');
      return;
    }

    setResetting(true);
    try {
      await adminApi.resetPassword(resetTarget.id, {
        newPassword: resetFormData.newPassword.trim(),
        mustChangePassword: resetFormData.mustChangePassword,
      });

      setIsResetModalOpen(false);
      setResetSuccessData({
        user: resetTarget,
        password: resetFormData.newPassword.trim(),
      });
      setResetCopied(false);
      toast.success(`Đã cấp lại mật khẩu cho ${resetTarget.fullName}!`);
    } catch (err) {
      const msg =
        err.response?.data?.message ||
        err.response?.data?.errors?.[0] ||
        'Lỗi khi cấp lại mật khẩu.';
      toast.error(msg);
    } finally {
      setResetting(false);
    }
  };

  const handleCopyResetCredentials = () => {
    if (!resetSuccessData) return;
    const text = `Thông tin mật khẩu mới HRM Online:\n- Nhân sự: ${resetSuccessData.user.fullName}\n- Email: ${resetSuccessData.user.email}\n- Mật khẩu mới: ${resetSuccessData.password}\n- Yêu cầu: Đổi mật khẩu ở lần đăng nhập tiếp theo.\n- Đăng nhập tại: http://localhost:5173`;
    navigator.clipboard.writeText(text);
    setResetCopied(true);
    toast.success('Đã sao chép thông tin mật khẩu vào bộ nhớ tạm!');
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Quản lý Nhân sự</h1>
          <p className="text-sm text-slate-500 mt-1">Danh sách nhân viên, phân quyền vai trò và cấp tài khoản bảo mật.</p>
        </div>

        <button
          onClick={handleOpenAdd}
          className="inline-flex items-center gap-2 px-5 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-md shadow-blue-500/20 transition-all cursor-pointer"
        >
          <UserPlus className="w-4 h-4" />
          Thêm nhân sự mới
        </button>
      </div>

      {/* Search & Status Filter */}
      <div className="bg-white p-4 rounded-3xl border border-slate-100 shadow-xs flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <form
          onSubmit={(e) => {
            e.preventDefault();
            setPage(1);
            fetchUsers();
          }}
          className="relative flex-1 max-w-md"
        >
          <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder="Tìm theo họ tên, email, mã nhân sự..."
            className="w-full pl-9 pr-3.5 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
          />
        </form>

        <div className="flex items-center gap-1.5 p-1 bg-slate-100 rounded-xl">
          <button
            type="button"
            onClick={() => {
              setStatusFilter('all');
              setPage(1);
            }}
            className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-all cursor-pointer ${
              statusFilter === 'all'
                ? 'bg-white text-slate-800 shadow-xs'
                : 'text-slate-500 hover:text-slate-800'
            }`}
          >
            Tất cả
          </button>
          <button
            type="button"
            onClick={() => {
              setStatusFilter('active');
              setPage(1);
            }}
            className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-all cursor-pointer ${
              statusFilter === 'active'
                ? 'bg-white text-emerald-700 shadow-xs'
                : 'text-slate-500 hover:text-slate-800'
            }`}
          >
            Đang hoạt động
          </button>
          <button
            type="button"
            onClick={() => {
              setStatusFilter('inactive');
              setPage(1);
            }}
            className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-all cursor-pointer ${
              statusFilter === 'inactive'
                ? 'bg-white text-rose-700 shadow-xs'
                : 'text-slate-500 hover:text-slate-800'
            }`}
          >
            Đã vô hiệu hóa
          </button>
        </div>
      </div>

      {/* Table */}
      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {loading ? (
          <div className="p-6">
            <TableSkeleton rows={5} cols={7} />
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50/80 text-xs font-bold uppercase text-slate-400 border-b border-slate-100">
                <tr>
                  <th className="py-3.5 px-6">Mã & Họ tên</th>
                  <th className="py-3.5 px-4">Email đăng nhập</th>
                  <th className="py-3.5 px-4">Vai trò</th>
                  <th className="py-3.5 px-4">Phòng ban</th>
                  <th className="py-3.5 px-4">Quỹ phép cấp</th>
                  <th className="py-3.5 px-4">Trạng thái</th>
                  <th className="py-3.5 px-6 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {users.map((u) => (
                  <tr key={u.id} className="hover:bg-slate-50/50 transition-colors">
                    <td className="py-4 px-6">
                      <div className="font-bold text-slate-800">{u.fullName}</div>
                      <span className="text-[11px] font-mono text-slate-400">NV{657912330 + u.id}</span>
                    </td>
                    <td className="py-4 px-4 text-slate-600 font-medium">{u.email}</td>
                    <td className="py-4 px-4">
                      <span
                        className={`text-xs font-bold px-2.5 py-1 rounded-full ${
                          u.role === 'Admin' || u.role === 'HR'
                            ? 'bg-purple-50 text-purple-700 border border-purple-200'
                            : u.role === 'Manager'
                            ? 'bg-blue-50 text-blue-700 border border-blue-200'
                            : 'bg-slate-100 text-slate-700'
                        }`}
                      >
                        {u.role}
                      </span>
                    </td>
                    <td className="py-4 px-4 font-semibold text-slate-700">
                      {u.department || 'Chưa gán'}
                    </td>
                    <td className="py-4 px-4 font-bold text-slate-800">
                      {u.leaveDays} ngày
                    </td>
                    <td className="py-4 px-4 whitespace-nowrap">
                      {u.isActive ? (
                        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-50 text-emerald-700 border border-emerald-200">
                          <span className="w-1.5 h-1.5 rounded-full bg-emerald-500"></span>
                          Đang hoạt động
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-rose-50 text-rose-700 border border-rose-200">
                          <span className="w-1.5 h-1.5 rounded-full bg-rose-500"></span>
                          Đã vô hiệu hóa
                        </span>
                      )}
                    </td>
                    <td className="py-4 px-6 text-right space-x-1 whitespace-nowrap">
                      <button
                        onClick={() => handleOpenResetPassword(u)}
                        className="p-1.5 text-slate-400 hover:text-amber-600 hover:bg-amber-50 rounded-lg transition-colors cursor-pointer"
                        title="Cấp lại mật khẩu"
                      >
                        <KeyRound className="w-4 h-4" />
                      </button>
                      <button
                        onClick={() => handleOpenEdit(u)}
                        className="p-1.5 text-slate-400 hover:text-blue-600 hover:bg-blue-50 rounded-lg transition-colors cursor-pointer"
                        title="Chỉnh sửa"
                      >
                        <Pencil className="w-4 h-4" />
                      </button>
                      {u.isActive ? (
                        <button
                          onClick={() => setDeleteTarget(u)}
                          className="p-1.5 text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors cursor-pointer"
                          title="Vô hiệu hóa (Khóa tài khoản)"
                        >
                          <Lock className="w-4 h-4" />
                        </button>
                      ) : (
                        <button
                          onClick={() => handleRestoreUser(u)}
                          className="p-1.5 text-slate-400 hover:text-emerald-600 hover:bg-emerald-50 rounded-lg transition-colors cursor-pointer"
                          title="Khôi phục (Mở khóa tài khoản)"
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

      {/* Pagination & Info */}
      {!loading && (
        <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 pb-24">
          {/* Thông tin tổng số */}
          <p className="text-sm text-slate-500">
            Hiển thị{' '}
            <span className="font-bold text-slate-700">
              {Math.min((page - 1) * pageSize + 1, totalCount)}–{Math.min(page * pageSize, totalCount)}
            </span>{' '}
            trong tổng số{' '}
            <span className="font-bold text-slate-700">{totalCount}</span> nhân sự
          </p>

          <div className="flex items-center gap-3">
            {/* Dropdown số dòng/trang */}
            <div className="flex items-center gap-2 text-sm text-slate-500">
              <span>Hiển thị:</span>
              <select
                value={pageSize}
                onChange={(e) => { setPageSize(Number(e.target.value)); setPage(1); }}
                className="px-2 py-1.5 bg-white border border-slate-200 rounded-lg text-sm font-semibold text-slate-700 focus:outline-none focus:ring-2 focus:ring-blue-500 cursor-pointer"
              >
                {[10, 20, 50, 100].map((s) => (
                  <option key={s} value={s}>{s} dòng</option>
                ))}
              </select>
            </div>

            {/* Nút phân trang */}
            {totalCount > pageSize && (
              <div className="flex items-center gap-1">
                <button
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                  disabled={page === 1}
                  className="px-3 py-1.5 text-sm font-semibold rounded-lg border border-slate-200 bg-white text-slate-600 hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer transition-colors"
                >
                  ← Trước
                </button>

                {Array.from({ length: Math.ceil(totalCount / pageSize) }, (_, i) => i + 1)
                  .filter((p) => p === 1 || p === Math.ceil(totalCount / pageSize) || Math.abs(p - page) <= 1)
                  .reduce((acc, p, idx, arr) => {
                    if (idx > 0 && p - arr[idx - 1] > 1) acc.push('...');
                    acc.push(p);
                    return acc;
                  }, [])
                  .map((item, idx) =>
                    item === '...' ? (
                      <span key={`ellipsis-${idx}`} className="px-2 text-slate-400 text-sm">…</span>
                    ) : (
                      <button
                        key={item}
                        onClick={() => setPage(item)}
                        className={`px-3 py-1.5 text-sm font-bold rounded-lg border transition-colors cursor-pointer ${
                          page === item
                            ? 'bg-blue-600 text-white border-blue-600 shadow-sm shadow-blue-500/20'
                            : 'bg-white text-slate-600 border-slate-200 hover:bg-slate-50'
                        }`}
                      >
                        {item}
                      </button>
                    )
                  )}

                <button
                  onClick={() => setPage((p) => Math.min(Math.ceil(totalCount / pageSize), p + 1))}
                  disabled={page >= Math.ceil(totalCount / pageSize)}
                  className="px-3 py-1.5 text-sm font-semibold rounded-lg border border-slate-200 bg-white text-slate-600 hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer transition-colors"
                >
                  Sau →
                </button>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Modal Add / Edit */}
      <Modal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        title={editingUser ? 'Chỉnh sửa nhân sự' : 'Thêm nhân sự mới (Cấp tài khoản)'}
      >
        <form onSubmit={handleSave} className="space-y-4">
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Họ và tên
            </label>
            <input
              type="text"
              required
              value={formData.fullName}
              onChange={(e) => setFormData({ ...formData, fullName: e.target.value })}
              placeholder="Ví dụ: Nguyễn Văn A"
              className="w-full px-3.5 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Email đăng nhập công vụ
            </label>
            <input
              type="email"
              required
              value={formData.email}
              onChange={(e) => setFormData({ ...formData, email: e.target.value })}
              placeholder="name@company.com"
              className="w-full px-3.5 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            />
          </div>

          <div>
            <div className="flex items-center justify-between mb-1">
              <label className="text-xs font-bold uppercase tracking-wider text-slate-600">
                Mật khẩu khởi tạo {editingUser && '(Để trống nếu giữ nguyên)'}
              </label>
              {!editingUser && (
                <button
                  type="button"
                  onClick={generateRandomPassword}
                  className="text-xs font-semibold text-blue-600 hover:text-blue-700 inline-flex items-center gap-1 cursor-pointer"
                >
                  <KeyRound className="w-3.5 h-3.5" />
                  Tạo mật khẩu ngẫu nhiên
                </button>
              )}
            </div>
            <div className="relative">
              <input
                type={showPassword ? 'text' : 'password'}
                required={!editingUser}
                value={formData.password}
                onChange={(e) => setFormData({ ...formData, password: e.target.value })}
                placeholder={editingUser ? '••••••••' : 'Nhập mật khẩu (tối thiểu 6 ký tự)...'}
                className="w-full px-3.5 pr-11 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
              />
              <button
                type="button"
                onClick={() => setShowPassword(!showPassword)}
                className="absolute right-3.5 top-3 text-slate-400 hover:text-slate-600 cursor-pointer"
              >
                {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
              </button>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Vai trò hệ thống
              </label>
              <select
                value={formData.role}
                onChange={(e) => setFormData({ ...formData, role: e.target.value })}
                className="w-full px-3.5 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-semibold focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
              >
                <option value="Employee">Employee (Nhân viên)</option>
                <option value="Manager">Manager (Quản lý)</option>
                <option value="HR">HR (Nhân sự)</option>
                <option value="Admin">Admin (Quản trị)</option>
              </select>
            </div>

            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Quỹ phép năm cấp
              </label>
              <input
                type="number"
                min="0"
                max="365"
                value={formData.leaveDays}
                onChange={(e) => setFormData({ ...formData, leaveDays: e.target.value })}
                className="w-full px-3.5 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Phòng ban
            </label>
            <select
              value={formData.departmentId}
              onChange={(e) => setFormData({ ...formData, departmentId: e.target.value })}
              className="w-full px-3.5 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm font-medium focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-600"
            >
              <option value="">-- Chưa gán phòng ban --</option>
              {departments.map((d) => (
                <option key={d.id} value={d.id}>
                  {d.name} ({d.code})
                </option>
              ))}
            </select>
          </div>

          <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-100">
            <button
              type="button"
              onClick={() => setIsModalOpen(false)}
              className="px-4 py-2.5 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={saving}
              className="px-6 py-2.5 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-md shadow-blue-600/20 disabled:opacity-50 cursor-pointer"
            >
              {saving ? 'Đang lưu...' : editingUser ? 'Cập nhật' : 'Tạo tài khoản'}
            </button>
          </div>
        </form>
      </Modal>

      {/* Success Created Credentials Modal */}
      {createdAccount && (
        <Modal
          isOpen={!!createdAccount}
          onClose={() => setCreatedAccount(null)}
          title="Tạo tài khoản thành công"
        >
          <div className="space-y-4">
            <div className="p-4 bg-emerald-50 border border-emerald-200 rounded-2xl flex items-start gap-3">
              <ShieldCheck className="w-5 h-5 text-emerald-600 shrink-0 mt-0.5" />
              <div>
                <p className="text-sm font-bold text-emerald-900">Tài khoản đã lưu vào cơ sở dữ liệu và được băm mật khẩu bảo mật (BCrypt)!</p>
                <p className="text-xs text-emerald-700 mt-1">
                  Đồng thời hệ thống đã tự động cấp Quỹ phép năm hiện tại cho nhân sự. Hãy sao chép thông tin bên dưới để gửi cho nhân viên đăng nhập.
                </p>
              </div>
            </div>

            <div className="bg-slate-50 p-4 rounded-2xl border border-slate-200 space-y-2 text-sm">
              <div className="flex justify-between py-1 border-b border-slate-200/60">
                <span className="text-slate-500 font-medium">Họ và tên:</span>
                <span className="font-bold text-slate-800">{createdAccount.fullName}</span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-200/60">
                <span className="text-slate-500 font-medium">Email đăng nhập:</span>
                <span className="font-mono font-bold text-blue-600">{createdAccount.email}</span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-200/60">
                <span className="text-slate-500 font-medium">Mật khẩu khởi tạo:</span>
                <span className="font-mono font-bold text-rose-600">{createdAccount.password}</span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-200/60">
                <span className="text-slate-500 font-medium">Vai trò:</span>
                <span className="font-bold text-slate-700">{createdAccount.role}</span>
              </div>
              <div className="flex justify-between py-1">
                <span className="text-slate-500 font-medium">Phòng ban:</span>
                <span className="font-semibold text-slate-700">{createdAccount.department}</span>
              </div>
            </div>

            <div className="flex items-center justify-end gap-3 pt-2">
              <button
                type="button"
                onClick={handleCopyCredentials}
                className="inline-flex items-center gap-2 px-5 py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-sm rounded-xl shadow-md shadow-emerald-600/20 transition-all cursor-pointer"
              >
                {copied ? <Check className="w-4 h-4" /> : <Copy className="w-4 h-4" />}
                {copied ? 'Đã sao chép!' : 'Sao chép thông tin'}
              </button>
              <button
                type="button"
                onClick={() => setCreatedAccount(null)}
                className="px-5 py-2.5 bg-slate-100 hover:bg-slate-200 text-slate-700 font-semibold text-sm rounded-xl cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        </Modal>
      )}

      {/* Modal Cấp lại mật khẩu (Admin Reset Password) */}
      <Modal
        isOpen={isResetModalOpen}
        onClose={() => !resetting && setIsResetModalOpen(false)}
        title={`Cấp lại mật khẩu: ${resetTarget?.fullName || ''}`}
      >
        <form onSubmit={handleSaveResetPassword} className="space-y-4">
          <div className="bg-amber-50 border border-amber-200 rounded-2xl p-4 text-xs text-amber-800 space-y-1">
            <p className="font-bold flex items-center gap-1.5 text-amber-900">
              <KeyRound className="w-4 h-4" /> Lưu ý quản trị viên:
            </p>
            <p>
              Mật khẩu mới sẽ được mã hóa và lưu trực tiếp xuống Database. Toàn bộ phiên đăng nhập cũ (Refresh Token) của nhân viên <strong>{resetTarget?.fullName}</strong> ({resetTarget?.email}) sẽ bị thu hồi ngay lập tức để bảo vệ tài khoản.
            </p>
          </div>

          <div>
            <div className="flex items-center justify-between mb-1.5">
              <label className="text-xs font-bold uppercase tracking-wider text-slate-600">
                Mật khẩu mới <span className="text-rose-500">*</span>
              </label>
              <button
                type="button"
                onClick={() => {
                  const p = generateStrongPassword();
                  setResetFormData((prev) => ({ ...prev, newPassword: p }));
                  setShowResetPassword(true);
                  toast.success(`Đã tạo mật khẩu ngẫu nhiên: ${p}`);
                }}
                className="text-xs text-blue-600 hover:text-blue-700 font-semibold flex items-center gap-1 cursor-pointer"
              >
                Tạo ngẫu nhiên
              </button>
            </div>
            <div className="relative">
              <input
                type={showResetPassword ? 'text' : 'password'}
                required
                value={resetFormData.newPassword}
                onChange={(e) =>
                  setResetFormData({ ...resetFormData, newPassword: e.target.value })
                }
                placeholder="Tối thiểu 8 ký tự (hoa, thường, số)"
                className="w-full pl-3.5 pr-20 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:bg-white focus:outline-none focus:ring-2 focus:ring-amber-500 transition-all font-mono"
              />
              <div className="absolute right-2 top-2 flex items-center gap-1">
                <button
                  type="button"
                  onClick={() => {
                    navigator.clipboard.writeText(resetFormData.newPassword);
                    toast.success('Đã sao chép mật khẩu!');
                  }}
                  className="p-1 text-slate-400 hover:text-slate-600 cursor-pointer"
                  title="Sao chép"
                >
                  <Copy className="w-4 h-4" />
                </button>
                <button
                  type="button"
                  onClick={() => setShowResetPassword(!showResetPassword)}
                  className="p-1 text-slate-400 hover:text-slate-600 cursor-pointer"
                  title="Hiện/Ẩn"
                >
                  {showResetPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                </button>
              </div>
            </div>
            <p className="text-[11px] text-slate-400 mt-1">
              Quy chuẩn: Tối thiểu 8 ký tự, gồm ít nhất 1 chữ hoa, 1 chữ thường và 1 chữ số.
            </p>
          </div>

          <div className="pt-1">
            <label className="flex items-start gap-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={resetFormData.mustChangePassword}
                onChange={(e) =>
                  setResetFormData({
                    ...resetFormData,
                    mustChangePassword: e.target.checked,
                  })
                }
                className="mt-0.5 w-4 h-4 text-blue-600 rounded border-slate-300 focus:ring-blue-500"
              />
              <div className="text-xs">
                <span className="font-bold text-slate-700">
                  Yêu cầu nhân viên đổi mật khẩu ở lần đăng nhập tiếp theo
                </span>
                <p className="text-slate-400 mt-0.5">
                  Nhân viên sẽ bắt buộc đổi mật khẩu mới ngay khi đăng nhập trước khi được sử dụng hệ thống.
                </p>
              </div>
            </label>
          </div>

          <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-100">
            <button
              type="button"
              disabled={resetting}
              onClick={() => setIsResetModalOpen(false)}
              className="px-4 py-2.5 text-sm font-semibold text-slate-600 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
            >
              Hủy bỏ
            </button>
            <button
              type="submit"
              disabled={resetting || !resetFormData.newPassword}
              className="px-5 py-2.5 bg-amber-600 hover:bg-amber-700 text-white font-bold text-sm rounded-xl shadow-md shadow-amber-600/20 transition-all flex items-center gap-2 cursor-pointer disabled:bg-slate-300"
            >
              <KeyRound className="w-4 h-4" />
              {resetting ? 'Đang cập nhật...' : 'Cấp lại mật khẩu'}
            </button>
          </div>
        </form>
      </Modal>

      {/* Modal hiển thị thông tin sau khi Reset thành công */}
      {resetSuccessData && (
        <Modal
          isOpen={true}
          onClose={() => setResetSuccessData(null)}
          title="Cấp lại mật khẩu thành công!"
        >
          <div className="space-y-4">
            <div className="flex items-start gap-3 p-4 bg-emerald-50 rounded-2xl border border-emerald-200">
              <ShieldCheck className="w-5 h-5 text-emerald-600 shrink-0 mt-0.5" />
              <div>
                <p className="text-sm font-bold text-emerald-900">
                  Mật khẩu mới đã được cập nhật thành công vào Database!
                </p>
                <p className="text-xs text-emerald-700 mt-1">
                  Hãy sao chép thông tin mật khẩu bên dưới để gửi cho nhân viên đăng nhập.
                </p>
              </div>
            </div>

            <div className="bg-slate-50 p-4 rounded-2xl border border-slate-200 space-y-2 text-sm">
              <div className="flex justify-between py-1 border-b border-slate-200/60">
                <span className="text-slate-500 font-medium">Nhân sự:</span>
                <span className="font-bold text-slate-800">{resetSuccessData.user.fullName}</span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-200/60">
                <span className="text-slate-500 font-medium">Email:</span>
                <span className="font-mono font-bold text-blue-600">{resetSuccessData.user.email}</span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-200/60">
                <span className="text-slate-500 font-medium">Mật khẩu mới:</span>
                <span className="font-mono font-bold text-amber-600 text-base">{resetSuccessData.password}</span>
              </div>
              <div className="flex justify-between py-1">
                <span className="text-slate-500 font-medium">Bắt buộc đổi mật khẩu:</span>
                <span className="font-semibold text-emerald-600">Có (ở lần đăng nhập tới)</span>
              </div>
            </div>

            <div className="flex items-center justify-end gap-3 pt-2">
              <button
                type="button"
                onClick={handleCopyResetCredentials}
                className="inline-flex items-center gap-2 px-5 py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-sm rounded-xl shadow-md shadow-emerald-600/20 transition-all cursor-pointer"
              >
                {resetCopied ? <Check className="w-4 h-4" /> : <Copy className="w-4 h-4" />}
                {resetCopied ? 'Đã sao chép!' : 'Sao chép thông tin'}
              </button>
              <button
                type="button"
                onClick={() => setResetSuccessData(null)}
                className="px-5 py-2.5 bg-slate-100 hover:bg-slate-200 text-slate-700 font-semibold text-sm rounded-xl cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        </Modal>
      )}

      {/* Confirm Deactivate (Soft Delete) */}
      <ConfirmDialog
        isOpen={!!deleteTarget}
        onClose={() => setDeleteTarget(null)}
        onConfirm={handleDelete}
        title="Vô hiệu hóa tài khoản"
        message={`Bạn có chắc muốn vô hiệu hóa tài khoản của nhân sự "${deleteTarget?.fullName}"? Toàn bộ phiên đăng nhập sẽ bị thu hồi và các đơn xin nghỉ đang chờ duyệt sẽ tự động được hủy.`}
        confirmText="Vô hiệu hóa"
        isDanger={true}
        loading={deleting}
      />
    </div>
  );
};
