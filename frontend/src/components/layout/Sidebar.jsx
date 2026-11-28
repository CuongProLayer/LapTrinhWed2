import React from 'react';
import { NavLink } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import {
  LayoutDashboard,
  CalendarPlus,
  History,
  CheckSquare,
  CalendarDays,
  BarChart3,
  Users,
  Building2,
  CalendarCheck,
  Briefcase,
  ShieldCheck,
  X
} from 'lucide-react';

export const Sidebar = ({ isOpen, onClose }) => {
  const { role, isRole } = useAuth();

  const isEmployee = isRole('Employee');
  const isManager = isRole('Manager');
  const isAdminOrHR = isRole('Admin', 'HR');

  const navClass = ({ isActive }) =>
    `flex items-center gap-3 px-3.5 py-2.5 rounded-xl font-medium text-sm transition-all ${
      isActive
        ? 'bg-blue-600 text-white shadow-xs font-semibold'
        : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100/80'
    }`;

  const handleNavClick = () => {
    if (onClose) onClose();
  };

  return (
    <>
      {/* Backdrop for mobile */}
      {isOpen && (
        <div
          onClick={onClose}
          className="fixed inset-0 bg-slate-900/40 backdrop-blur-xs z-40 lg:hidden transition-opacity"
        />
      )}

      <aside
        className={`fixed lg:static inset-y-0 left-0 z-50 w-64 bg-white border-r border-slate-200 flex flex-col shrink-0 min-h-screen transition-transform duration-200 ease-in-out ${
          isOpen ? 'translate-x-0 shadow-2xl' : '-translate-x-full lg:translate-x-0'
        }`}
      >
        {/* Brand with close button on mobile */}
        <div className="h-16 flex items-center justify-between px-6 border-b border-slate-100">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 rounded-xl bg-gradient-to-tr from-blue-600 to-indigo-600 flex items-center justify-center text-white shadow-xs">
              <Briefcase className="w-5 h-5" />
            </div>
            <div>
              <h1 className="text-base font-bold text-slate-800 tracking-tight leading-tight">HRM Online</h1>
              <p className="text-[11px] font-medium text-slate-400">Quản lý nghỉ phép</p>
            </div>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="p-1.5 text-slate-400 hover:text-slate-700 rounded-lg lg:hidden cursor-pointer"
            title="Đóng menu"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Nav List */}
        <nav className="flex-1 p-4 space-y-6 overflow-y-auto" onClick={handleNavClick}>
          {/* Nhân viên Section */}
          <div>
            <p className="px-3 text-[11px] font-bold uppercase tracking-wider text-slate-400 mb-2">
              Nhân viên
            </p>
            <div className="space-y-1">
              <NavLink to="/employee/dashboard" className={navClass}>
                <LayoutDashboard className="w-4 h-4" />
                Tổng quan quỹ phép
              </NavLink>
              <NavLink to="/employee/create-request" className={navClass}>
                <CalendarPlus className="w-4 h-4" />
                Tạo đơn xin nghỉ
              </NavLink>
              <NavLink to="/employee/my-requests" className={navClass}>
                <History className="w-4 h-4" />
                Lịch sử đơn của tôi
              </NavLink>
            </div>
          </div>

          {/* Quản lý Section */}
          {(isManager || isAdminOrHR) && (
            <div>
              <p className="px-3 text-[11px] font-bold uppercase tracking-wider text-slate-400 mb-2">
                Quản lý phòng ban
              </p>
              <div className="space-y-1">
                <NavLink to="/manager/pending-approvals" className={navClass}>
                  <CheckSquare className="w-4 h-4" />
                  Duyệt đơn nghỉ phép
                </NavLink>
                <NavLink to="/manager/team-calendar" className={navClass}>
                  <CalendarDays className="w-4 h-4" />
                  Lịch nghỉ phòng ban
                </NavLink>
              </div>
            </div>
          )}

          {/* Quản trị viên Section */}
          {isAdminOrHR && (
            <div>
              <p className="px-3 text-[11px] font-bold uppercase tracking-wider text-slate-400 mb-2">
                Quản trị & Báo cáo
              </p>
              <div className="space-y-1">
                <NavLink to="/admin/dashboard" className={navClass}>
                  <BarChart3 className="w-4 h-4" />
                  Dashboard thống kê
                </NavLink>
                <NavLink to="/admin/users" className={navClass}>
                  <Users className="w-4 h-4" />
                  Quản lý Nhân sự
                </NavLink>
                <NavLink to="/admin/departments" className={navClass}>
                  <Building2 className="w-4 h-4" />
                  Quản lý Phòng ban
                </NavLink>
                <NavLink to="/admin/holidays" className={navClass}>
                  <CalendarCheck className="w-4 h-4" />
                  Quản lý Ngày lễ
                </NavLink>
                <NavLink to="/admin/audit-logs" className={navClass}>
                  <ShieldCheck className="w-4 h-4" />
                  Nhật ký hệ thống
                </NavLink>
              </div>
            </div>
          )}
        </nav>

        {/* Role footer badge */}
        <div className="p-4 border-t border-slate-100 bg-slate-50/50">
          <div className="flex items-center gap-3">
            <div className="w-2.5 h-2.5 rounded-full bg-emerald-500 ring-4 ring-emerald-50" />
            <div className="text-xs">
              <span className="text-slate-400">Vai trò: </span>
              <span className="font-semibold text-slate-700">{role || 'Employee'}</span>
            </div>
          </div>
        </div>
      </aside>
    </>
  );
};

export default Sidebar;
