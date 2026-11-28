import React, { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { assistantApi } from '../../api/assistantApi';
import { leaveApi } from '../../api/leaveApi';
import {
  X,
  Send,
  RotateCcw,
  Sparkles,
  Database,
  ArrowRight,
  MessageSquare,
  HelpCircle,
  CheckCircle2,
  FileText,
  Loader2,
  Calendar,
  Clock,
  ShieldCheck,
  Check,
  AlertCircle
} from 'lucide-react';
import toast from 'react-hot-toast';

export const AssistantWidget = () => {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [isOpen, setIsOpen] = useState(false);
  const [inputMessage, setInputMessage] = useState('');
  const [loading, setLoading] = useState(false);
  const [mode, setMode] = useState('LOCAL_DB'); // 'AI' | 'LOCAL_DB'
  const [messages, setMessages] = useState([]);
  const messagesEndRef = useRef(null);

  // Quản lý trạng thái cho Phiếu nháp xin nghỉ phép (Draft Card)
  const [draftReasons, setDraftReasons] = useState({});
  const [submittingIndex, setSubmittingIndex] = useState(null);
  const [submittedIndices, setSubmittedIndices] = useState(new Set());

  // Tự động xóa lịch sử chat khi đăng xuất hoặc đổi tài khoản
  useEffect(() => {
    setMessages([]);
    setDraftReasons({});
    setSubmittedIndices(new Set());
    setIsOpen(false);
  }, [user?.id]);

  // Cuộn xuống tin nhắn mới nhất
  useEffect(() => {
    if (isOpen) {
      messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
    }
  }, [messages, loading, isOpen]);

  if (!user) return null;

  const role = user.role || 'Employee';
  const isManagerOrAdmin = role === 'Manager' || role === 'Admin' || role === 'HR';

  // Quick Chips theo vai trò (thêm chip mẫu tạo đơn 2 bước)
  const defaultQuickChips = isManagerOrAdmin
    ? [
        'Hôm nay có ai đang nghỉ?',
        'Có bao nhiêu đơn đang chờ duyệt?',
        'Tôi còn mấy ngày nghỉ năm nay?',
        '30 ngày tới ngày nào đã kín 3/3?',
      ]
    : [
        'Tôi muốn xin nghỉ ngày 30/11/2026 lý do việc gia đình',
        'Tôi còn mấy ngày nghỉ năm nay?',
        '30 ngày tới ngày nào đã kín 3/3?',
        'Xem lịch sử đơn của tôi',
        'Các ngày lễ sắp tới?',
        'Quy định nghỉ phép là gì?',
      ];

  const handleSend = async (textToSend) => {
    const text = (textToSend || inputMessage).trim();
    if (!text || loading) return;

    const userTurn = { sender: 'user', text };
    const updatedMessages = [...messages, userTurn];
    setMessages(updatedMessages);
    setInputMessage('');
    setLoading(true);

    try {
      // Chuẩn bị lịch sử tối đa 6 tin gần nhất
      const history = updatedMessages.slice(-6).map((m) => ({
        sender: m.sender,
        message: m.text,
      }));

      const res = await assistantApi.chat({
        message: text,
        year: new Date().getFullYear(),
        history,
      });

      const data = res.data || res;
      setMode(data.mode || 'LOCAL_DB');

      const nextMsgIndex = updatedMessages.length;
      if (data.draftLeaveRequest && data.draftLeaveRequest.suggestedReason) {
        setDraftReasons((prev) => ({
          ...prev,
          [nextMsgIndex]: data.draftLeaveRequest.suggestedReason,
        }));
      }

      setMessages((prev) => [
        ...prev,
        {
          sender: 'assistant',
          text: data.reply,
          mode: data.mode,
          actionLink: data.actionLink,
          suggestedQuestions: data.suggestedQuestions,
          draftLeaveRequest: data.draftLeaveRequest,
        },
      ]);
    } catch (err) {
      if (err.response?.status === 429) {
        const rateLimitMsg =
          err.response?.data?.message ||
          'Bạn gửi tin nhắn hơi nhanh rồi, vui lòng đợi vài giây rồi nhắn lại nhé.';
        toast.error(rateLimitMsg);
        setMessages((prev) => [
          ...prev,
          {
            sender: 'assistant',
            text: `⏳ **Bạn gửi tin nhắn hơi nhanh rồi!**\n${rateLimitMsg}`,
            mode: 'LOCAL_DB',
          },
        ]);
      } else {
        toast.error('Không thể kết nối với Trợ lý HRM. Vui lòng thử lại.');
        setMessages((prev) => [
          ...prev,
          {
            sender: 'assistant',
            text: '⚠️ Đã xảy ra lỗi khi kết nối với máy chủ. Vui lòng thử lại sau ít giây.',
            mode: 'LOCAL_DB',
          },
        ]);
      }
    } finally {
      setLoading(false);
    }
  };

  const handleResetChat = () => {
    setMessages([]);
    setInputMessage('');
    setDraftReasons({});
    setSubmittedIndices(new Set());
  };

  // Định dạng ngày hiển thị dd/MM/yyyy
  const formatDateVN = (dateStr) => {
    if (!dateStr) return '';
    try {
      const clean = dateStr.split('T')[0];
      const parts = clean.split('-');
      if (parts.length === 3) {
        return `${parts[2]}/${parts[1]}/${parts[0]}`;
      }
      return dateStr;
    } catch {
      return dateStr;
    }
  };

  // Xử lý nộp đơn trực tiếp từ Draft Card (bảo vệ chống submit 2 lần)
  const handleSubmitDraft = async (draft, idx) => {
    if (submittingIndex !== null || submittedIndices.has(idx)) return;
    const reason = (draftReasons[idx] ?? draft.suggestedReason ?? '').trim();
    if (!reason || reason.length < 5) {
      toast.error('Lý do xin nghỉ không được để trống và phải có ít nhất 5 ký tự.');
      return;
    }

    setSubmittingIndex(idx);
    try {
      await leaveApi.createRequest({
        userId: user.id,
        leaveTypeId: 1, // Quỹ chung 12 ngày duy nhất
        startDate: draft.startDate,
        endDate: draft.endDate,
        session: draft.session,
        reason,
        attachmentUrl: '',
      });

      setSubmittedIndices((prev) => new Set(prev).add(idx));
      toast.success('Đã gửi đơn xin nghỉ phép thành công!');
      window.dispatchEvent(new CustomEvent('notification-received'));

      // Thông báo bot xác nhận thành công
      setMessages((prev) => [
        ...prev,
        {
          sender: 'assistant',
          text: `🎉 **Đã gửi đơn xin nghỉ phép thành công!**\nĐơn xin nghỉ ngày **${formatDateVN(draft.startDate)}** (${draft.requestedDays} ngày làm việc) của bạn đã được lưu vào hệ thống và gửi đến Quản lý phê duyệt.`,
          mode: 'LOCAL_DB',
          actionLink: {
            label: 'Xem lịch sử đơn của tôi',
            url: '/employee/my-requests',
          },
        },
      ]);
    } catch (err) {
      const msg = err.response?.data?.message || err.response?.data?.errors?.[0] || 'Lỗi khi gửi đơn xin nghỉ phép.';
      toast.error(msg);
    } finally {
      setSubmittingIndex(null);
    }
  };

  // Điều hướng sang Form tạo đơn đầy đủ (truyền state)
  const handleOpenFormWithDraft = (draft, idx) => {
    const reason = (draftReasons[idx] ?? draft.suggestedReason ?? '').trim();
    navigate('/employee/create-request', {
      state: {
        startDate: draft.startDate,
        endDate: draft.endDate,
        session: draft.session,
        reason,
      },
    });
    setIsOpen(false);
  };

  // Helper render markdown an toàn: **in đậm**, *in nghiêng*, _in nghiêng_, gạch đầu dòng • hoặc -
  const renderFormattedInline = (inlineText) => {
    if (!inlineText) return null;
    // Tách thành các token: **bold**, *italic*, _italic_
    const regex = /(\*\*.*?\*\*|\*[^*\n]+?\*|_[^_\n]+?_)/g;
    const tokens = [];
    let lastIndex = 0;
    let match;

    while ((match = regex.exec(inlineText)) !== null) {
      if (match.index > lastIndex) {
        tokens.push({ type: 'text', content: inlineText.substring(lastIndex, match.index) });
      }
      const raw = match[0];
      if (raw.startsWith('**') && raw.endsWith('**')) {
        tokens.push({ type: 'bold', content: raw.slice(2, -2) });
      } else if (raw.startsWith('*') && raw.endsWith('*')) {
        tokens.push({ type: 'italic', content: raw.slice(1, -1) });
      } else if (raw.startsWith('_') && raw.endsWith('_')) {
        tokens.push({ type: 'italic', content: raw.slice(1, -1) });
      }
      lastIndex = regex.lastIndex;
    }

    if (lastIndex < inlineText.length) {
      tokens.push({ type: 'text', content: inlineText.substring(lastIndex) });
    }

    return tokens.map((token, i) => {
      if (token.type === 'bold') {
        return (
          <strong key={i} className="font-bold text-slate-900">
            {token.content}
          </strong>
        );
      }
      if (token.type === 'italic') {
        return (
          <em key={i} className="italic text-slate-700">
            {token.content}
          </em>
        );
      }
      // Dọn sạch các ký tự '*' đơn lẻ còn sót lại
      const cleanContent = token.content.replace(/\*/g, '');
      return <span key={i}>{cleanContent}</span>;
    });
  };

  const renderFormattedText = (text) => {
    if (!text) return null;
    const lines = text.split('\n');

    return (
      <div className="space-y-1.5 text-xs sm:text-sm leading-relaxed">
        {lines.map((line, idx) => {
          const trimmed = line.trim();
          if (!trimmed) {
            return <div key={idx} className="h-1" />;
          }

          // Kiểm tra danh sách đầu dòng (bullet: •, -, *)
          const isBullet = trimmed.startsWith('•') || trimmed.startsWith('- ') || trimmed.startsWith('* ');
          if (isBullet) {
            const cleanLine = trimmed.replace(/^[•\-*]\s*/, '');
            return (
              <div key={idx} className="flex items-start gap-1.5 pl-1.5">
                <span className="text-amber-500 font-bold shrink-0 mt-0.5">•</span>
                <div className="flex-1 text-slate-700">{renderFormattedInline(cleanLine)}</div>
              </div>
            );
          }

          return (
            <p key={idx} className="text-slate-800">
              {renderFormattedInline(line)}
            </p>
          );
        })}
      </div>
    );
  };

  return (
    <div className="fixed bottom-5 right-5 z-40 select-none font-sans">
      {/* Floating Action Button: Nguyên con Pikachu vẫy tay không nền */}
      {!isOpen && (
        <button
          type="button"
          onClick={() => setIsOpen(true)}
          className="group relative flex items-center justify-center p-0 bg-transparent hover:scale-110 active:scale-95 transition-all duration-200 cursor-pointer focus:outline-none"
          title="Mở Trợ lý Pikachu"
        >
          <div className="relative">
            <img
              src="/pikachu.png"
              alt="Pikachu HRM"
              className="w-20 h-20 sm:w-24 sm:h-24 object-contain filter drop-shadow-[0_8px_16px_rgba(0,0,0,0.25)] hover:drop-shadow-[0_12px_22px_rgba(245,158,11,0.5)] transition-all animate-bounce"
              style={{ animationDuration: '2.5s' }}
            />
            {/* Online Green Ping Indicator */}
            <span className="absolute top-1 right-2 flex h-3.5 w-3.5">
              <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-75"></span>
              <span className="relative inline-flex rounded-full h-3.5 w-3.5 bg-emerald-500 border-2 border-white shadow-xs"></span>
            </span>
          </div>

          {/* Tooltip Hover Bubble */}
          <span className="absolute right-24 top-1/2 -translate-y-1/2 px-3.5 py-2 bg-slate-900/95 backdrop-blur-md text-white text-xs font-bold rounded-2xl whitespace-nowrap opacity-0 group-hover:opacity-100 transition-all shadow-xl pointer-events-none border border-amber-400/30 flex items-center gap-1.5">
            <span>⚡ Pika-pika! Bấm để hỏi tôi</span>
          </span>
        </button>
      )}

      {/* Chat Window */}
      {isOpen && (
        <div className="w-[92vw] sm:w-[390px] h-[550px] max-h-[85vh] bg-white rounded-3xl shadow-2xl border border-slate-100 flex flex-col overflow-hidden animate-in fade-in slide-in-from-bottom-5 duration-200">
          {/* Header */}
          <div className="p-4 bg-gradient-to-r from-blue-600 via-indigo-600 to-violet-700 text-white flex items-center justify-between shrink-0 shadow-sm">
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 rounded-2xl bg-white/20 backdrop-blur-md flex items-center justify-center shadow-inner overflow-hidden border border-white/20">
                <img
                  src="/pikachu.png"
                  alt="Pikachu"
                  className="w-8 h-8 object-contain drop-shadow-sm"
                />
              </div>
              <div>
                <div className="flex items-center gap-2">
                  <h3 className="text-sm font-bold tracking-tight">Trợ lý Pikachu (HRM)</h3>
                  {mode === 'AI' ? (
                    <span className="inline-flex items-center gap-1 px-2 py-0.5 bg-violet-400/30 backdrop-blur-md text-[10px] font-bold rounded-full text-violet-100 border border-violet-300/30">
                      <Sparkles className="w-2.5 h-2.5" /> AI Gemini
                    </span>
                  ) : (
                    <span className="inline-flex items-center gap-1 px-2 py-0.5 bg-white/20 backdrop-blur-md text-[10px] font-bold rounded-full text-white/90">
                      <Database className="w-2.5 h-2.5" /> Dữ liệu thật
                    </span>
                  )}
                </div>
                <p className="text-[11px] text-blue-100 opacity-90">Tra cứu tức thời từ Database</p>
              </div>
            </div>

            <div className="flex items-center gap-1">
              <button
                type="button"
                onClick={handleResetChat}
                className="p-1.5 text-white/80 hover:text-white hover:bg-white/20 rounded-xl transition-colors cursor-pointer"
                title="Làm mới đoạn chat"
              >
                <RotateCcw className="w-4 h-4" />
              </button>
              <button
                type="button"
                onClick={() => setIsOpen(false)}
                className="p-1.5 text-white/80 hover:text-white hover:bg-white/20 rounded-xl transition-colors cursor-pointer"
                title="Đóng cửa sổ"
              >
                <X className="w-5 h-5" />
              </button>
            </div>
          </div>

          {/* Messages Body */}
          <div className="flex-1 p-4 overflow-y-auto space-y-4 bg-slate-50/60">
            {/* Welcome Bubble */}
            {messages.length === 0 && (
              <div className="space-y-3.5">
                <div className="p-4 bg-white rounded-2xl rounded-tl-xs border border-slate-100 shadow-xs space-y-2">
                  <div className="flex items-center gap-2 text-amber-600 font-bold text-xs">
                    <img src="/pikachu.png" alt="Pikachu" className="w-5 h-5 object-contain" />
                    <span>Pika-pika! Xin chào, {user.fullName}!</span>
                  </div>
                  <p className="text-xs text-slate-600 leading-relaxed">
                    Tôi là Trợ lý Pikachu kết nối trực tiếp với Database của hệ thống. Bạn có thể tra cứu nhanh hạn mức 12 ngày phép, lịch sử đơn, ngày lễ hoặc ngày kín lịch!
                  </p>
                </div>

                {/* Quick Chips */}
                <div>
                  <p className="text-[11px] font-bold text-slate-400 uppercase tracking-wider mb-2">
                    Gợi ý câu hỏi nhanh:
                  </p>
                  <div className="flex flex-wrap gap-1.5">
                    {defaultQuickChips.map((chip, idx) => (
                      <button
                        key={idx}
                        type="button"
                        onClick={() => handleSend(chip)}
                        className="px-3 py-1.5 bg-white hover:bg-blue-50 text-slate-700 hover:text-blue-700 text-xs font-semibold rounded-xl border border-slate-200/80 shadow-2xs hover:border-blue-300 transition-all text-left cursor-pointer"
                      >
                        {chip}
                      </button>
                    ))}
                  </div>
                </div>
              </div>
            )}

            {/* Conversation Messages */}
            {messages.map((msg, idx) => (
              <div
                key={idx}
                className={`flex ${
                  msg.sender === 'user' ? 'justify-end' : 'justify-start items-start gap-2.5'
                }`}
              >
                {msg.sender === 'assistant' && (
                  <img
                    src="/pikachu.png"
                    alt="Pikachu"
                    className="w-7 h-7 object-contain shrink-0 mt-0.5 drop-shadow-xs"
                  />
                )}

                <div
                  className={`max-w-[85%] p-3.5 rounded-2xl shadow-xs ${
                    msg.sender === 'user'
                      ? 'bg-blue-600 text-white rounded-br-xs'
                      : 'bg-white text-slate-800 rounded-bl-xs border border-slate-100'
                  }`}
                >
                  {msg.sender === 'user' ? (
                    <p className="text-xs sm:text-sm whitespace-pre-wrap">{msg.text}</p>
                  ) : (
                    <div className="space-y-3">
                      {renderFormattedText(msg.text)}

                      {/* Action Link Button */}
                      {msg.actionLink && (
                        <div className="pt-1.5 border-t border-slate-100">
                          <button
                            type="button"
                            onClick={() => {
                              navigate(msg.actionLink.url);
                              setIsOpen(false);
                            }}
                            className="inline-flex items-center gap-1.5 px-3 py-1.5 bg-blue-50 hover:bg-blue-100 text-blue-700 text-xs font-bold rounded-xl transition-all cursor-pointer"
                          >
                            <span>{msg.actionLink.label.replace(/[→->]/g, '').trim()}</span>
                            <ArrowRight className="w-3.5 h-3.5" />
                          </button>
                        </div>
                      )}

                      {/* Phiếu nháp đơn nghỉ phép (Draft Card) - Xác nhận 2 bước */}
                      {msg.draftLeaveRequest && msg.draftLeaveRequest.canSubmit && (
                        <div className="mt-2.5 p-3.5 bg-gradient-to-br from-amber-50/70 via-white to-blue-50/60 rounded-2xl border border-amber-200 shadow-2xs space-y-3">
                          {/* Card Header */}
                          <div className="flex items-center justify-between pb-2 border-b border-amber-100/80">
                            <div className="flex items-center gap-1.5 text-xs font-bold text-amber-900">
                              <span className="text-base">📋</span>
                              <span>Phiếu nháp xin nghỉ phép</span>
                            </div>
                            <span className="inline-flex items-center gap-1 px-2 py-0.5 bg-emerald-100 text-emerald-800 text-[10px] font-bold rounded-full">
                              <ShieldCheck className="w-3 h-3 text-emerald-600" />
                              Còn suất ({msg.draftLeaveRequest.maxConcurrentCountInRange}/3 người)
                            </span>
                          </div>

                          {/* Chi tiết ngày nghỉ & hạn mức */}
                          <div className="grid grid-cols-2 gap-2 text-[11px]">
                            <div className="bg-white/90 p-2 rounded-xl border border-slate-100">
                              <span className="text-slate-400 block text-[10px]">Thời gian nghỉ</span>
                              <span className="font-semibold text-slate-800">
                                {msg.draftLeaveRequest.startDate === msg.draftLeaveRequest.endDate
                                  ? formatDateVN(msg.draftLeaveRequest.startDate)
                                  : `${formatDateVN(msg.draftLeaveRequest.startDate)} - ${formatDateVN(msg.draftLeaveRequest.endDate)}`}
                              </span>
                            </div>

                            <div className="bg-white/90 p-2 rounded-xl border border-slate-100">
                              <span className="text-slate-400 block text-[10px]">Ca nghỉ</span>
                              <span className="font-semibold text-slate-800">
                                {msg.draftLeaveRequest.session === 'Morning'
                                  ? 'Ca sáng (0.5 ngày)'
                                  : msg.draftLeaveRequest.session === 'Afternoon'
                                  ? 'Ca chiều (0.5 ngày)'
                                  : 'Cả ngày (1.0 ngày)'}
                              </span>
                            </div>

                            <div className="bg-white/90 p-2 rounded-xl border border-slate-100">
                              <span className="text-slate-400 block text-[10px]">Số ngày tính</span>
                              <span className="font-semibold text-blue-700">
                                {msg.draftLeaveRequest.requestedDays} ngày làm việc
                              </span>
                            </div>

                            <div className="bg-white/90 p-2 rounded-xl border border-slate-100">
                              <span className="text-slate-400 block text-[10px]">Quỹ phép sau khi trừ</span>
                              <span className="font-semibold text-emerald-700">
                                {msg.draftLeaveRequest.remainingDaysAfter} / 12 ngày
                              </span>
                            </div>
                          </div>

                          {/* Nhập/Chỉnh sửa lý do */}
                          <div className="space-y-1">
                            <label className="text-[10px] font-bold text-slate-500 uppercase tracking-wider block">
                              Lý do xin nghỉ <span className="text-rose-500">*</span>
                            </label>
                            <textarea
                              rows={2}
                              disabled={submittedIndices.has(idx) || submittingIndex === idx}
                              value={
                                draftReasons[idx] !== undefined
                                  ? draftReasons[idx]
                                  : msg.draftLeaveRequest.suggestedReason || ''
                              }
                              onChange={(e) =>
                                setDraftReasons((prev) => ({
                                  ...prev,
                                  [idx]: e.target.value,
                                }))
                              }
                              placeholder="Nhập lý do xin nghỉ (tối thiểu 5 ký tự)..."
                              className="w-full px-2.5 py-1.5 bg-white border border-slate-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:ring-1 focus:ring-amber-500 focus:border-amber-500 resize-none disabled:bg-slate-100 disabled:text-slate-500"
                            />
                          </div>

                          {/* Nhóm nút bấm xác nhận */}
                          <div className="pt-1 flex flex-col sm:flex-row gap-2">
                            {submittedIndices.has(idx) ? (
                              <div className="w-full py-2 px-3 bg-emerald-50 text-emerald-700 border border-emerald-200 rounded-xl text-xs font-bold flex items-center justify-center gap-1.5">
                                <Check className="w-4 h-4 text-emerald-600" />
                                <span>Đã nộp đơn thành công</span>
                              </div>
                            ) : (
                              <>
                                <button
                                  type="button"
                                  disabled={submittingIndex === idx}
                                  onClick={() => handleSubmitDraft(msg.draftLeaveRequest, idx)}
                                  className="flex-1 inline-flex items-center justify-center gap-1.5 px-3 py-2 bg-gradient-to-r from-emerald-600 to-teal-600 hover:from-emerald-700 hover:to-teal-700 text-white text-xs font-bold rounded-xl shadow-xs transition-all cursor-pointer disabled:opacity-50"
                                >
                                  {submittingIndex === idx ? (
                                    <>
                                      <Loader2 className="w-3.5 h-3.5 animate-spin" />
                                      <span>Đang gửi...</span>
                                    </>
                                  ) : (
                                    <>
                                      <CheckCircle2 className="w-3.5 h-3.5" />
                                      <span>Xác nhận gửi đơn</span>
                                    </>
                                  )}
                                </button>

                                <button
                                  type="button"
                                  disabled={submittingIndex === idx}
                                  onClick={() => handleOpenFormWithDraft(msg.draftLeaveRequest, idx)}
                                  className="inline-flex items-center justify-center gap-1.5 px-3 py-2 bg-white hover:bg-slate-100 text-slate-700 text-xs font-semibold rounded-xl border border-slate-200 transition-all cursor-pointer"
                                  title="Mở toàn bộ trang tạo đơn để bổ sung file đính kèm"
                                >
                                  <FileText className="w-3.5 h-3.5 text-slate-500" />
                                  <span>Mở Form (đính kèm)</span>
                                </button>
                              </>
                            )}
                          </div>
                        </div>
                      )}
                    </div>
                  )}
                </div>
              </div>
            ))}

            {/* Suggested questions from Assistant */}
            {messages.length > 0 &&
              messages[messages.length - 1]?.sender === 'assistant' &&
              messages[messages.length - 1]?.suggestedQuestions?.length > 0 && (
                <div className="pl-9 flex flex-wrap gap-1.5">
                  {messages[messages.length - 1].suggestedQuestions.map((q, qIdx) => (
                    <button
                      key={qIdx}
                      type="button"
                      onClick={() => handleSend(q)}
                      className="px-2.5 py-1 bg-white hover:bg-indigo-50 text-slate-600 hover:text-indigo-600 text-[11px] font-medium rounded-lg border border-slate-200 transition-colors text-left cursor-pointer"
                    >
                      {q}
                    </button>
                  ))}
                </div>
              )}

            {/* Typing Indicator */}
            {loading && (
              <div className="flex items-start gap-2.5">
                <img
                  src="/pikachu.png"
                  alt="Pikachu"
                  className="w-7 h-7 object-contain shrink-0 mt-0.5 animate-bounce"
                />
                <div className="p-3.5 bg-white text-slate-500 rounded-2xl rounded-bl-xs border border-slate-100 shadow-xs flex items-center gap-1.5">
                  <div className="w-2 h-2 rounded-full bg-amber-500 animate-bounce"></div>
                  <div className="w-2 h-2 rounded-full bg-blue-500 animate-bounce [animation-delay:0.2s]"></div>
                  <div className="w-2 h-2 rounded-full bg-indigo-500 animate-bounce [animation-delay:0.4s]"></div>
                  <span className="text-xs text-slate-400 font-medium ml-1">Pikachu đang tra cứu dữ liệu...</span>
                </div>
              </div>
            )}

            <div ref={messagesEndRef} />
          </div>

          {/* Input Footer */}
          <div className="p-3 bg-white border-t border-slate-100 shrink-0">
            <form
              onSubmit={(e) => {
                e.preventDefault();
                handleSend();
              }}
              className="flex items-center gap-2"
            >
              <input
                type="text"
                value={inputMessage}
                onChange={(e) => setInputMessage(e.target.value)}
                placeholder="Nhập câu hỏi tra cứu..."
                disabled={loading}
                className="flex-1 px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-2xl text-xs sm:text-sm text-slate-800 focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-600 transition-all disabled:opacity-50 font-medium"
              />
              <button
                type="submit"
                disabled={loading || !inputMessage.trim()}
                className="w-10 h-10 rounded-2xl bg-gradient-to-tr from-blue-600 to-indigo-600 hover:from-blue-700 hover:to-indigo-700 text-white flex items-center justify-center transition-all disabled:opacity-40 disabled:cursor-not-allowed shadow-md shadow-blue-500/20 cursor-pointer shrink-0"
                title="Gửi câu hỏi"
              >
                <Send className="w-4 h-4" />
              </button>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
