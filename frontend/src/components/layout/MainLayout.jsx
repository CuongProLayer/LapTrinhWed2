import React, { useState } from 'react';
import { Outlet } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { Sidebar } from './Sidebar';
import { Topbar } from './Topbar';
import { ChangePasswordModal } from '../common/ChangePasswordModal';
import { AssistantWidget } from '../common/AssistantWidget';

export const MainLayout = () => {
  const { user } = useAuth();
  const [isMobileSidebarOpen, setIsMobileSidebarOpen] = useState(false);
  const mustChange = user?.mustChangePassword === true;

  return (
    <div className="flex min-h-screen bg-slate-50">
      <Sidebar
        isOpen={isMobileSidebarOpen}
        onClose={() => setIsMobileSidebarOpen(false)}
      />
      <div className="flex-1 flex flex-col min-w-0">
        <Topbar onToggleSidebar={() => setIsMobileSidebarOpen(!isMobileSidebarOpen)} />
        <main className="flex-1 p-4 sm:p-6 lg:p-8 max-w-7xl w-full mx-auto animate-in fade-in duration-150">
          <Outlet />
        </main>
      </div>

      {/* Trợ lý HRM tra cứu trực tiếp dữ liệu thật */}
      <AssistantWidget />

      {/* Bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên hoặc khi vừa được Admin reset */}
      {mustChange && (
        <ChangePasswordModal
          isOpen={true}
          isForced={true}
          onClose={() => {}}
        />
      )}
    </div>
  );
};

export default MainLayout;
