import React from 'react';
import { ConfirmModal } from './ConfirmModal';

// Re-export để tương thích ngược hoàn toàn với các component đang import ConfirmDialog
export const ConfirmDialog = (props) => {
  return <ConfirmModal {...props} />;
};

export default ConfirmDialog;
