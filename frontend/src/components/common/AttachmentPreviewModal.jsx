import React, { useState } from 'react';
import { Modal } from './Modal';
import { ExternalLink, Download, FileText, AlertCircle, Image as ImageIcon } from 'lucide-react';

export const isImageFile = (url) => {
  if (!url) return false;
  return /\.(jpe?g|png|webp|gif|bmp)($|\?)/i.test(url);
};

export const isPdfFile = (url) => {
  if (!url) return false;
  return /\.pdf($|\?)/i.test(url);
};

export const getAttachmentFullUrl = (url) => {
  if (!url) return '';
  if (url.startsWith('http://') || url.startsWith('https://')) return url;
  const baseUrl = import.meta.env.VITE_API_BASE_URL?.replace('/api', '') || 'http://localhost:5136';
  return `${baseUrl}${url.startsWith('/') ? '' : '/'}${url}`;
};

export const handleAttachmentClick = (attachmentUrl, openImageModal) => {
  if (!attachmentUrl) return;
  const fullUrl = getAttachmentFullUrl(attachmentUrl);

  if (isImageFile(attachmentUrl)) {
    if (openImageModal) {
      openImageModal(fullUrl);
    } else {
      window.open(fullUrl, '_blank', 'noopener,noreferrer');
    }
  } else {
    // PDF hoặc file khác: mở tab mới an toàn
    window.open(fullUrl, '_blank', 'noopener,noreferrer');
  }
};

export const AttachmentPreviewModal = ({
  isOpen,
  onClose,
  attachmentUrl,
  title = 'Xem tài liệu minh chứng',
}) => {
  const [imgError, setImgError] = useState(false);
  const fullUrl = getAttachmentFullUrl(attachmentUrl);
  const isImage = isImageFile(attachmentUrl);

  return (
    <Modal isOpen={isOpen} onClose={onClose} title={title} maxWidth="max-w-2xl">
      <div className="space-y-4">
        {isImage && !imgError ? (
          <div className="relative rounded-2xl overflow-hidden bg-slate-950 flex items-center justify-center max-h-[70vh] border border-slate-200">
            <img
              src={fullUrl}
              alt="Minh chứng"
              onError={() => setImgError(true)}
              className="max-h-[65vh] w-auto object-contain mx-auto transition-transform duration-200"
            />
          </div>
        ) : (
          <div className="p-8 text-center bg-slate-50 border border-slate-200 rounded-2xl flex flex-col items-center justify-center gap-3">
            <div className="w-12 h-12 rounded-2xl bg-blue-100 text-blue-600 flex items-center justify-center">
              {imgError ? <AlertCircle className="w-6 h-6 text-rose-500" /> : <FileText className="w-6 h-6" />}
            </div>
            <div>
              <p className="text-sm font-bold text-slate-800">
                {imgError ? 'Không thể tải ảnh minh chứng' : 'Tài liệu dạng tệp tin'}
              </p>
              <p className="text-xs text-slate-500 mt-1 max-w-sm">
                {imgError
                  ? 'Ảnh có thể đã bị di chuyển hoặc không thể hiển thị trực tiếp. Bạn có thể mở ở tab mới hoặc tải xuống.'
                  : 'Tài liệu đính kèm có thể được mở trực tiếp trong trình xem của trình duyệt.'}
              </p>
            </div>
          </div>
        )}

        {/* Footer actions */}
        <div className="flex items-center justify-between pt-3 border-t border-slate-100">
          <span className="text-xs text-slate-400 font-mono truncate max-w-xs">
            {attachmentUrl ? attachmentUrl.split('/').pop() : ''}
          </span>

          <div className="flex items-center gap-2">
            <a
              href={fullUrl}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1.5 px-3.5 py-2 text-xs font-bold text-slate-700 bg-slate-100 hover:bg-slate-200 rounded-xl transition-colors cursor-pointer"
            >
              <ExternalLink className="w-3.5 h-3.5" />
              Mở tab mới
            </a>
            <a
              href={fullUrl}
              download
              className="inline-flex items-center gap-1.5 px-3.5 py-2 text-xs font-bold text-white bg-blue-600 hover:bg-blue-700 rounded-xl transition-colors shadow-xs cursor-pointer"
            >
              <Download className="w-3.5 h-3.5" />
              Tải file
            </a>
          </div>
        </div>
      </div>
    </Modal>
  );
};

export default AttachmentPreviewModal;
