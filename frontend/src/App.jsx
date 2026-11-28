import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider, useAuth } from './context/AuthContext';
import { ProtectedRoute } from './routes/ProtectedRoute';
import { MainLayout } from './components/layout/MainLayout';
import { ErrorBoundary } from './components/common/ErrorBoundary';
import { Toaster } from 'react-hot-toast';

// Pages
import { Login } from './pages/auth/Login';
import { EmployeeDashboard } from './pages/employee/Dashboard';
import { CreateLeaveRequest } from './pages/employee/CreateLeaveRequest';
import { MyLeaveRequests } from './pages/employee/MyLeaveRequests';
import { PendingApprovals } from './pages/manager/PendingApprovals';
import { TeamCalendar } from './pages/manager/TeamCalendar';
import { AdminDashboard } from './pages/admin/Dashboard';
import { UsersManagement } from './pages/admin/UsersManagement';
import { DepartmentsManagement } from './pages/admin/DepartmentsManagement';
import { LeaveTypesManagement } from './pages/admin/LeaveTypesManagement';
import { HolidaysManagement } from './pages/admin/HolidaysManagement';
import { AuditLogsManagement } from './pages/admin/AuditLogsManagement';
import { Forbidden } from './pages/common/Forbidden';
import { NotFound } from './pages/common/NotFound';

// Root redirect based on role
const RootRedirect = () => {
  const { role, isAuthenticated, loading } = useAuth();

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-slate-50">
        <div className="w-10 h-10 border-4 border-blue-600 border-t-transparent rounded-full animate-spin" />
      </div>
    );
  }

  if (!isAuthenticated) return <Navigate to="/login" replace />;

  const r = (role || '').toLowerCase();
  if (r === 'admin' || r === 'hr') {
    return <Navigate to="/admin/dashboard" replace />;
  }
  if (r === 'manager') {
    return <Navigate to="/manager/pending-approvals" replace />;
  }
  return <Navigate to="/employee/dashboard" replace />;
};

export const App = () => {
  return (
    <ErrorBoundary>
      <BrowserRouter>
        <AuthProvider>
          <Toaster
            position="top-center"
            toastOptions={{
              duration: 3500,
              style: {
                borderRadius: '16px',
                background: '#1e293b',
                color: '#fff',
                fontSize: '13px',
                padding: '12px 16px',
              },
            }}
          />
          <Routes>
            {/* Public */}
            <Route path="/login" element={<Login />} />
            <Route path="/403" element={<Forbidden />} />

          {/* Root redirect */}
          <Route path="/" element={<RootRedirect />} />

          {/* Protected Routes inside MainLayout */}
          <Route element={<ProtectedRoute />}>
            <Route element={<MainLayout />}>
              {/* Employee Routes (Available to all logged in users) */}
              <Route path="/employee/dashboard" element={<EmployeeDashboard />} />
              <Route path="/employee/create-request" element={<CreateLeaveRequest />} />
              <Route path="/employee/my-requests" element={<MyLeaveRequests />} />

              {/* Manager Routes (Manager, HR, Admin) */}
              <Route element={<ProtectedRoute allowedRoles={['Manager', 'HR', 'Admin']} />}>
                <Route path="/manager/pending-approvals" element={<PendingApprovals />} />
                <Route path="/manager/team-calendar" element={<TeamCalendar />} />
              </Route>

              {/* HR / Admin Routes */}
              <Route element={<ProtectedRoute allowedRoles={['HR', 'Admin']} />}>
                <Route path="/admin/dashboard" element={<AdminDashboard />} />
                <Route path="/admin/users" element={<UsersManagement />} />
                <Route path="/admin/departments" element={<DepartmentsManagement />} />
                <Route path="/admin/leave-types" element={<LeaveTypesManagement />} />
                <Route path="/admin/holidays" element={<HolidaysManagement />} />
                <Route path="/admin/audit-logs" element={<AuditLogsManagement />} />
              </Route>

              {/* Alias Redirects chống 404 cho các đường dẫn cũ và biến thể URL */}
              <Route path="/manager/approvals" element={<Navigate to="/manager/pending-approvals" replace />} />
              <Route path="/manager/approval" element={<Navigate to="/manager/pending-approvals" replace />} />
              <Route path="/employee/history" element={<Navigate to="/employee/my-requests" replace />} />
              <Route path="/employee/requests" element={<Navigate to="/employee/my-requests" replace />} />
              <Route path="/employee/my-leave-requests" element={<Navigate to="/employee/my-requests" replace />} />
              <Route path="/employee/create" element={<Navigate to="/employee/create-request" replace />} />
              <Route path="/manager/calendar" element={<Navigate to="/manager/team-calendar" replace />} />
            </Route>
          </Route>

          {/* 404 */}
          <Route path="*" element={<NotFound />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  </ErrorBoundary>
);
};

export default App;
