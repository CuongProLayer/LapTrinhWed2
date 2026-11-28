import toast from 'react-hot-toast';

// Wrap toast methods to automatically deduplicate identical messages by setting a stable ID
const originalError = toast.error.bind(toast);
const originalSuccess = toast.success.bind(toast);

toast.error = (message, options = {}) => {
  const id = options.id || (typeof message === 'string' ? `err-${message}` : undefined);
  return originalError(message, { id, ...options });
};

toast.success = (message, options = {}) => {
  const id = options.id || (typeof message === 'string' ? `succ-${message}` : undefined);
  return originalSuccess(message, { id, ...options });
};

export default toast;
