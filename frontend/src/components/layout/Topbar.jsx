import React, { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { signalRService } from '../../services/signalRService';
import { notificationApi } from '../../api/notificationApi';
import { ChangePasswordModal } from '../common/ChangePasswordModal';
import { formatRelativeTime } from '../../utils/formatDate';
import { resolveNotificationRoute } from '../../utils/resolveNotificationRoute';
import {
  Bell,
  LogOut,
  CheckCircle2,
  AlertCircle,
  Clock,
  Check,
  KeyRound,
  FileText,
  XCircle,
  ExternalLink,
  Menu,
  ChevronDown,
  User as UserIcon,
  Mail,
  Building2,
  Shield,
  Hash,
} from 'lucide-react';
import toast from 'react-hot-toast';

export const Topbar = ({ onToggleSidebar }) => {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [notifications, setNotifications] = useState([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [showNotifications, setShowNotifications] = useState(false);
  const [showProfileMenu, setShowProfileMenu] = useState(false);
  const [showChangePassword, setShowChangePassword] = useState(false);

  const notifPopoverRef = useRef(null);
  const profilePopoverRef = useRef(null);

  // Tải danh sách thông báo từ Database
  const fetchNotifications = async () => {
    try {
      const res = await notificationApi.getMyNotifications();
      const data = res.data || res || {};
      const items = data.items || [];
      setNotifications(items);
      setUnreadCount(data.unreadCount || 0);
    } catch (err) {
      console.warn('Lỗi khi tải thông báo:', err);
    }
  };

  useEffect(() => {
    if (user) {
      fetchNotifications();
    }
  }, [user?.id]);

  // Lắng nghe SignalR Notifications Real-time
  useEffect(() => {
    const unsubscribe = signalRService.onNotificationReceived((data) => {
      const newNotif = {
        id: data.id || Date.now(),
        userId: data.userId,
        title: data.title || 'Thông báo mới',
        message: data.message || '',
        type: data.type || 'NEW_REQUEST',
        relatedRequestId: data.relatedRequestId || data.leaveRequestId,
        redirectUrl: data.redirectUrl,
        createdAt: data.createdAt || new Date().toISOString(),
        isRead: false,
      };

      setNotifications((prev) => [newNotif, ...prev]);
      setUnreadCount((prev) => prev + 1);

      // Hiển thị Toast popup góc màn hình tùy biến theo Type
      toast(
        (t) => (
          <div
            onClick={() => {
              toast.dismiss(t.id);
              const targetUrl = resolveNotificationRoute(newNotif, user?.role);
              if (targetUrl) navigate(targetUrl);
            }}
            className="flex items-start gap-3 cursor-pointer"
          >
            <div
              className={`p-2 rounded-xl shrink-0 ${
                newNotif.type === 'APPROVED'
                  ? 'bg-emerald-100 text-emerald-600'
                  : newNotif.type === 'REJECTED'
                  ? 'bg-rose-100 text-rose-600'
                  : newNotif.type === 'CANCELLED'
                  ? 'bg-amber-100 text-amber-600'
                  : 'bg-blue-100 text-blue-600'
              }`}
            >
              {newNotif.type === 'APPROVED' ? (
                <CheckCircle2 className="w-5 h-5" />
              ) : newNotif.type === 'REJECTED' ? (
                <AlertCircle className="w-5 h-5" />
              ) : newNotif.type === 'CANCELLED' ? (
                <XCircle className="w-5 h-5" />
              ) : (
                <Bell className="w-5 h-5" />
              )}
            </div>
            <div className="flex-1 min-w-0">
              <p className="text-xs font-bold text-slate-800">{newNotif.title}</p>
              <p className="text-xs text-slate-600 mt-0.5 line-clamp-2">{newNotif.message}</p>
              <p className="text-[10px] text-blue-600 font-semibold mt-1 flex items-center gap-1">
                Bấm để xem chi tiết <ExternalLink className="w-2.5 h-2.5" />
              </p>
            </div>
          </div>
        ),
        { duration: 5000 }
      );

      // Phát sự kiện toàn cục để các trang tự động reload dữ liệu bảng
      window.dispatchEvent(new CustomEvent('notification-received', { detail: data }));
    });

    return () => unsubscribe();
  }, [navigate]);

  // Click outside to close notification & profile popovers
  useEffect(() => {
    const handleClickOutside = (e) => {
      if (notifPopoverRef.current && !notifPopoverRef.current.contains(e.target)) {
        setShowNotifications(false);
      }
      if (profilePopoverRef.current && !profilePopoverRef.current.contains(e.target)) {
        setShowProfileMenu(false);
      }
    };
    document.addEventListener('mousedown', handleClickOutside);
    return () => document.removeEventListener('mousedown', handleClickOutside);
  }, []);

  // Đọc tất cả thông báo
  const handleMarkAllAsRead = async () => {
    try {
      await notificationApi.markAllAsRead();
      setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })));
      setUnreadCount(0);
      toast.success('Đã đánh dấu tất cả thông báo là đã đọc.');
    } catch (err) {
      toast.error('Lỗi khi đánh dấu đã đọc.');
    }
  };

  // Bấm vào 1 thông báo
  const handleNotificationClick = async (n) => {
    if (!n.isRead) {
      try {
        await notificationApi.markAsRead(n.id);
        setNotifications((prev) =>
          prev.map((item) => (item.id === n.id ? { ...item, isRead: true } : item))
        );
        setUnreadCount((prev) => Math.max(0, prev - 1));
      } catch (err) {
        console.warn('Lỗi khi đánh dấu thông báo đã đọc:', err);
      }
    }

    setShowNotifications(false);

    const targetUrl = resolveNotificationRoute(n, user?.role);
    if (targetUrl) {
      navigate(targetUrl);
    }
  };

  const employeeCode = user?.id ? `NV${657912330 + user.id}` : 'NV-000';

  const getRoleBadgeClass = (role) => {
    const r = (role || '').toLowerCase();
    if (r === 'admin') return 'bg-purple-100 text-purple-700 border-purple-200';
    if (r === 'hr') return 'bg-indigo-100 text-indigo-700 border-indigo-200';
    if (r === 'manager') return 'bg-emerald-100 text-emerald-700 border-emerald-200';
    return 'bg-blue-100 text-blue-700 border-blue-200';
  };

  return (
    <header className="h-16 bg-white border-b border-slate-200 px-4 sm:px-6 lg:px-8 flex items-center justify-between sticky top-0 z-30 shadow-xs">
      {/* Left: Mobile hamburger & Logo/Title */}
      <div className="flex items-center gap-3">
        <button
          type="button"
          onClick={onToggleSidebar}
          className="lg:hidden p-2 text-slate-500 hover:text-slate-800 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
          aria-label="Mở menu"
        >
          <Menu className="w-5 h-5" />
        </button>
        <div>
          <h2 className="text-base sm:text-lg font-bold text-slate-800 tracking-tight flex items-center gap-2">
            Hệ thống Quản lý Ngày nghỉ
          </h2>
        </div>
      </div>

      <div className="flex items-center gap-2 sm:gap-4">
        {/* Real-time Notification Bell */}
        <div className="relative" ref={notifPopoverRef}>
          <button
            onClick={() => setShowNotifications(!showNotifications)}
            className="relative p-2.5 text-slate-500 hover:text-slate-800 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
            title="Thông báo"
          >
            <Bell className="w-5 h-5" />
            {unreadCount > 0 && (
              <span className="absolute top-1.5 right-1.5 min-w-[20px] h-5 px-1 bg-rose-500 text-white text-[11px] font-bold rounded-full flex items-center justify-center ring-2 ring-white animate-pulse">
                {unreadCount > 99 ? '99+' : unreadCount}
              </span>
            )}
          </button>

          {/* Notification Popover */}
          {showNotifications && (
            <div className="absolute right-0 mt-2 w-80 sm:w-96 bg-white rounded-2xl shadow-2xl border border-slate-100 py-3 z-50 animate-in fade-in slide-in-from-top-2 duration-150">
              <div className="flex items-center justify-between px-4 pb-3 border-b border-slate-100">
                <div className="flex items-center gap-2">
                  <h4 className="font-semibold text-slate-800 text-sm">Thông báo</h4>
                  {unreadCount > 0 && (
                    <span className="text-xs bg-rose-100 text-rose-700 font-bold px-2 py-0.5 rounded-full">
                      {unreadCount} mới
                    </span>
                  )}
                </div>
                {unreadCount > 0 && (
                  <button
                    onClick={handleMarkAllAsRead}
                    className="text-xs text-blue-600 hover:text-blue-800 font-medium flex items-center gap-1 cursor-pointer"
                  >
                    <Check className="w-3.5 h-3.5" />
                    Đọc tất cả
                  </button>
                )}
              </div>

              <div className="max-h-80 overflow-y-auto divide-y divide-slate-50">
                {notifications.length === 0 ? (
                  <div className="py-10 text-center text-slate-400 text-sm flex flex-col items-center gap-2">
                    <Bell className="w-8 h-8 text-slate-300 stroke-[1.5]" />
                    <p>Chưa có thông báo nào</p>
                  </div>
                ) : (
                  notifications.map((n) => (
                    <div
                      key={n.id}
                      onClick={() => handleNotificationClick(n)}
                      className={`p-3.5 hover:bg-slate-50/90 transition-colors cursor-pointer relative ${
                        !n.isRead ? 'bg-blue-50/40' : ''
                      }`}
                    >
                      <div className="flex items-start gap-3">
                        <div
                          className={`mt-0.5 p-1.5 rounded-lg shrink-0 ${
                            n.type === 'APPROVED'
                              ? 'bg-emerald-100 text-emerald-600'
                              : n.type === 'REJECTED'
                              ? 'bg-rose-100 text-rose-600'
                              : n.type === 'CANCELLED'
                              ? 'bg-amber-100 text-amber-600'
                              : 'bg-blue-100 text-blue-600'
                          }`}
                        >
                          {n.type === 'APPROVED' ? (
                            <CheckCircle2 className="w-4 h-4" />
                          ) : n.type === 'REJECTED' ? (
                            <AlertCircle className="w-4 h-4" />
                          ) : n.type === 'CANCELLED' ? (
                            <XCircle className="w-4 h-4" />
                          ) : (
                            <FileText className="w-4 h-4" />
                          )}
                        </div>
                        <div className="flex-1 min-w-0">
                          <div className="flex items-center justify-between gap-2">
                            <p
                              className={`text-xs font-bold truncate ${
                                !n.isRead ? 'text-blue-950 font-extrabold' : 'text-slate-800'
                              }`}
                            >
                              {n.title}
                            </p>
                            {!n.isRead && (
                              <span className="w-2 h-2 rounded-full bg-blue-600 shrink-0"></span>
                            )}
                          </div>
                          <p className="text-xs text-slate-600 mt-0.5 line-clamp-2 leading-relaxed">
                            {n.message}
                          </p>
                          <div className="flex items-center justify-between mt-1.5">
                            <span className="text-[10px] text-slate-400 flex items-center gap-1">
                              <Clock className="w-3 h-3" />
                              {formatRelativeTime(n.createdAt)}
                            </span>
                            {resolveNotificationRoute(n, user?.role) && (
                              <span className="text-[10px] text-blue-600 font-semibold flex items-center gap-0.5 hover:underline">
                                Xem ngay <ExternalLink className="w-2.5 h-2.5" />
                              </span>
                            )}
                          </div>
                        </div>
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>
          )}
        </div>

        {/* User Profile Popover & Quick Actions */}
        <div className="relative pl-2 sm:pl-3 border-l border-slate-200" ref={profilePopoverRef}>
          <button
            type="button"
            onClick={() => setShowProfileMenu(!showProfileMenu)}
            className="flex items-center gap-2.5 p-1.5 rounded-2xl hover:bg-slate-100 transition-colors cursor-pointer text-left group"
          >
            <div className="w-9 h-9 rounded-xl bg-gradient-to-tr from-blue-600 to-indigo-600 text-white font-bold flex items-center justify-center text-sm shadow-xs">
              {user?.fullName?.charAt(0)?.toUpperCase() || 'U'}
            </div>
            <div className="hidden sm:block">
              <p className="text-xs font-bold text-slate-800 truncate max-w-[130px] group-hover:text-blue-600 transition-colors">
                {user?.fullName || 'Người dùng'}
              </p>
              <p className="text-[11px] text-slate-400 truncate max-w-[130px]">
                {user?.department || user?.role || 'Nhân viên'}
              </p>
            </div>
            <ChevronDown className="w-4 h-4 text-slate-400 group-hover:text-slate-600 transition-transform duration-200 hidden sm:block" />
          </button>

          {/* Profile Dropdown Menu */}
          {showProfileMenu && (
            <div className="absolute right-0 mt-2 w-72 bg-white rounded-2xl shadow-2xl border border-slate-100 py-3 z-50 animate-in fade-in slide-in-from-top-2 duration-150">
              {/* Account summary */}
              <div className="px-4 pb-3 border-b border-slate-100">
                <div className="flex items-center gap-3">
                  <div className="w-11 h-11 rounded-2xl bg-gradient-to-tr from-blue-600 to-indigo-600 text-white font-bold flex items-center justify-center text-base shadow-sm">
                    {user?.fullName?.charAt(0)?.toUpperCase() || 'U'}
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="text-sm font-bold text-slate-800 truncate">{user?.fullName}</p>
                    <span
                      className={`inline-block mt-0.5 px-2 py-0.5 rounded-full text-[10px] font-bold border uppercase tracking-wider ${getRoleBadgeClass(
                        user?.role
                      )}`}
                    >
                      {user?.role || 'Employee'}
                    </span>
                  </div>
                </div>

                <div className="mt-3 pt-3 border-t border-slate-100/80 space-y-1.5 text-xs text-slate-600">
                  <div className="flex items-center gap-2">
                    <Hash className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                    <span className="font-mono font-semibold text-slate-700">{employeeCode}</span>
                  </div>
                  <div className="flex items-center gap-2 truncate">
                    <Mail className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                    <span className="truncate">{user?.email || 'N/A'}</span>
                  </div>
                  <div className="flex items-center gap-2 truncate">
                    <Building2 className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                    <span className="truncate">{user?.department || 'Chưa phân phòng ban'}</span>
                  </div>
                </div>
              </div>

              {/* Actions */}
              <div className="px-2 pt-2 space-y-1">
                <button
                  type="button"
                  onClick={() => {
                    setShowProfileMenu(false);
                    setShowChangePassword(true);
                  }}
                  className="w-full flex items-center gap-2.5 px-3 py-2 text-xs font-semibold text-slate-700 hover:text-blue-600 hover:bg-blue-50 rounded-xl transition-colors cursor-pointer"
                >
                  <KeyRound className="w-4 h-4 text-slate-400" />
                  Đổi mật khẩu cá nhân
                </button>

                <button
                  type="button"
                  onClick={() => {
                    setShowProfileMenu(false);
                    logout();
                  }}
                  className="w-full flex items-center gap-2.5 px-3 py-2 text-xs font-semibold text-rose-600 hover:bg-rose-50 rounded-xl transition-colors cursor-pointer"
                >
                  <LogOut className="w-4 h-4 text-rose-500" />
                  Đăng xuất hệ thống
                </button>
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Modal Đổi mật khẩu cá nhân */}
      <ChangePasswordModal
        isOpen={showChangePassword}
        onClose={() => setShowChangePassword(false)}
      />
    </header>
  );
};
