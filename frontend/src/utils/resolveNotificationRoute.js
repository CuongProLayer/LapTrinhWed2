/**
 * Chuẩn hóa đường dẫn điều hướng của thông báo.
 * Tự động sửa các đường dẫn cũ (/manager/approvals, /employee/history...)
 * và map theo Type / Title / Role khi redirectUrl bị rỗng hoặc không hợp lệ.
 */

export const resolveNotificationRoute = (notification, userRole = 'Employee') => {
  if (!notification) return '/employee/dashboard';

  const r = (userRole || '').toLowerCase();
  const isManagerOrAdmin = r === 'manager' || r === 'admin' || r === 'hr';
  const type = (notification.type || '').toUpperCase();
  const title = (notification.title || '').toLowerCase();
  const url = (notification.redirectUrl || '').trim();

  // 1. Nếu có URL, chuẩn hóa các link cũ sang link thực tế trong App.jsx
  if (url) {
    if (url === '/manager/approvals' || url === '/manager/approval') {
      return isManagerOrAdmin ? '/manager/pending-approvals' : '/employee/my-requests';
    }
    if (
      url === '/employee/history' ||
      url === '/employee/requests' ||
      url === '/employee/my-leave-requests'
    ) {
      return '/employee/my-requests';
    }
    if (url === '/employee/create') {
      return '/employee/create-request';
    }
    if (url === '/manager/calendar') {
      return '/manager/team-calendar';
    }
    if (url.startsWith('/')) {
      return url;
    }
  }

  // 2. Map theo Type khi URL rỗng hoặc cần fallback chuẩn theo nghiệp vụ
  if (type === 'NEW_REQUEST' || type === 'LEAVEPENDINGAPPROVAL') {
    return isManagerOrAdmin ? '/manager/pending-approvals' : '/employee/my-requests';
  }

  if (
    type === 'APPROVED' ||
    type === 'REJECTED' ||
    type === 'CANCELLED' ||
    type === 'LEAVEAPPROVED' ||
    type === 'LEAVEREJECTED' ||
    type === 'LEAVEPENDING'
  ) {
    return '/employee/my-requests';
  }

  if (title.includes('quỹ') || title.includes('năm mới') || type.includes('YEAR')) {
    return isManagerOrAdmin && (r === 'admin' || r === 'hr')
      ? '/admin/dashboard'
      : '/employee/dashboard';
  }

  if (title.includes('mật khẩu') || title.includes('password') || type === 'SYSTEM') {
    return isManagerOrAdmin && (r === 'admin' || r === 'hr')
      ? '/admin/dashboard'
      : '/employee/dashboard';
  }

  // 3. Fallback mặc định theo vai trò tài khoản
  if (r === 'admin' || r === 'hr') return '/admin/dashboard';
  if (r === 'manager') return '/manager/pending-approvals';
  return '/employee/dashboard';
};
