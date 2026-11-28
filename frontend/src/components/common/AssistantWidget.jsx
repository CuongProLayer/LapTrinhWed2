import React, { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { assistantApi } from '../../api/assistantApi';
import {
  Bot,
  X,
  Send,
  RotateCcw,
  Sparkles,
  Database,
  ArrowRight,
  MessageSquare,
  HelpCircle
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

  // Tự động xóa lịch sử chat khi đăng xuất hoặc đổi tài khoản
  useEffect(() => {
    setMessages([]);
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

  // Quick Chips theo vai trò
  const defaultQuickChips = isManagerOrAdmin
    ? [
        'Hôm nay có ai đang nghỉ?',
        'Có bao nhiêu đơn đang chờ duyệt?',
        'Tôi còn mấy ngày nghỉ năm nay?',
        '30 ngày tới ngày nào đã kín 3/3?',
      ]
    : [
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

      setMessages((prev) => [
        ...prev,
        {
          sender: 'assistant',
          text: data.reply,
          mode: data.mode,
          actionLink: data.actionLink,
          suggestedQuestions: data.suggestedQuestions,
        },
      ]);
    } catch (err) {
      toast.error('Không thể kết nối với Trợ lý HRM. Vui lòng thử lại.');
      setMessages((prev) => [
        ...prev,
        {
          sender: 'assistant',
          text: '⚠️ Đã xảy ra lỗi khi kết nối với máy chủ. Vui lòng thử lại sau ít giây.',
          mode: 'LOCAL_DB',
        },
      ]);
    } finally {
      setLoading(false);
    }
  };

  const handleResetChat = () => {
    setMessages([]);
    setInputMessage('');
  };

  // Helper format văn bản có markdown đơn giản: bold **...**, bullet •, newline
  const renderFormattedText = (text) => {
    if (!text) return null;
    const lines = text.split('\n');

    return (
      <div className="space-y-1 text-xs sm:text-sm leading-relaxed">
        {lines.map((line, idx) => {
          if (!line.trim()) {
            return <div key={idx} className="h-1.5" />;
          }

          // Thay thế **bold**
          const parts = line.split(/(\*\*.*?\*\*)/g);
          return (
            <p key={idx} className={line.startsWith('•') ? 'pl-2 text-slate-700' : ''}>
              {parts.map((part, pIdx) => {
                if (part.startsWith('**') && part.endsWith('**')) {
                  return (
                    <strong key={pIdx} className="font-bold text-slate-900">
                      {part.slice(2, -2)}
                    </strong>
                  );
                }
                return part;
              })}
            </p>
          );
        })}
      </div>
    );
  };

  return (
    <div className="fixed bottom-6 right-6 z-40 select-none font-sans">
      {/* Floating Action Button */}
      {!isOpen && (
        <button
          onClick={() => setIsOpen(true)}
          className="group relative flex items-center justify-center w-14 h-14 bg-gradient-to-tr from-blue-600 via-indigo-600 to-violet-600 text-white rounded-full shadow-xl shadow-blue-600/30 hover:scale-105 active:scale-95 transition-all duration-200 cursor-pointer"
          title="Mở Trợ lý HRM"
        >
          <Bot className="w-7 h-7 text-white animate-pulse" />
          <span className="absolute -top-1 -right-1 flex h-3.5 w-3.5">
            <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-75"></span>
            <span className="relative inline-flex rounded-full h-3.5 w-3.5 bg-emerald-500 border-2 border-white"></span>
          </span>

          {/* Tooltip Hover */}
          <span className="absolute right-16 px-3 py-1.5 bg-slate-800 text-white text-xs font-semibold rounded-xl whitespace-nowrap opacity-0 group-hover:opacity-100 transition-opacity shadow-lg pointer-events-none">
            Trợ lý HRM tra cứu dữ liệu
          </span>
        </button>
      )}

      {/* Chat Window */}
      {isOpen && (
        <div className="w-[92vw] sm:w-[390px] h-[540px] max-h-[85vh] bg-white rounded-3xl shadow-2xl border border-slate-100 flex flex-col overflow-hidden animate-in fade-in slide-in-from-bottom-5 duration-200">
          {/* Header */}
          <div className="p-4 bg-gradient-to-r from-blue-600 via-indigo-600 to-violet-700 text-white flex items-center justify-between shrink-0">
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 rounded-2xl bg-white/20 backdrop-blur-md flex items-center justify-center font-bold text-white shadow-inner">
                <Bot className="w-6 h-6" />
              </div>
              <div>
                <div className="flex items-center gap-2">
                  <h3 className="text-sm font-bold tracking-tight">Trợ lý HRM Online</h3>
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
                onClick={handleResetChat}
                className="p-1.5 text-white/80 hover:text-white hover:bg-white/20 rounded-xl transition-colors cursor-pointer"
                title="Làm mới đoạn chat"
              >
                <RotateCcw className="w-4 h-4" />
              </button>
              <button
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
                  <div className="flex items-center gap-2 text-indigo-600 font-bold text-xs">
                    <Sparkles className="w-4 h-4" />
                    <span>Xin chào, {user.fullName}!</span>
                  </div>
                  <p className="text-xs text-slate-600 leading-relaxed">
                    Tôi là Trợ lý HRM kết nối trực tiếp với Database của hệ thống. Bạn có thể tra cứu nhanh hạn mức 12 ngày phép, lịch sử đơn, ngày lễ hoặc ngày kín lịch.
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
                className={`flex flex-col ${msg.sender === 'user' ? 'items-end' : 'items-start'}`}
              >
                <div
                  className={`max-w-[88%] p-3.5 rounded-2xl shadow-xs ${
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
                            onClick={() => {
                              navigate(msg.actionLink.url);
                              setIsOpen(false);
                            }}
                            className="inline-flex items-center gap-1.5 px-3 py-1.5 bg-blue-50 hover:bg-blue-100 text-blue-700 text-xs font-bold rounded-xl transition-all cursor-pointer"
                          >
                            <span>{msg.actionLink.label}</span>
                            <ArrowRight className="w-3.5 h-3.5" />
                          </button>
                        </div>
                      )}
                    </div>
                  )}
                </div>

                {/* Suggested questions from Assistant */}
                {msg.sender === 'assistant' && msg.suggestedQuestions?.length > 0 && (
                  <div className="mt-2 flex flex-wrap gap-1.5 max-w-[88%]">
                    {msg.suggestedQuestions.map((q, qIdx) => (
                      <button
                        key={qIdx}
                        onClick={() => handleSend(q)}
                        className="px-2.5 py-1 bg-white hover:bg-indigo-50 text-slate-600 hover:text-indigo-600 text-[11px] font-medium rounded-lg border border-slate-200 transition-colors text-left cursor-pointer"
                      >
                        {q}
                      </button>
                    ))}
                  </div>
                )}
              </div>
            ))}

            {/* Typing Indicator */}
            {loading && (
              <div className="flex items-start">
                <div className="p-3.5 bg-white text-slate-500 rounded-2xl rounded-bl-xs border border-slate-100 shadow-xs flex items-center gap-1.5">
                  <div className="w-2 h-2 rounded-full bg-blue-500 animate-bounce"></div>
                  <div className="w-2 h-2 rounded-full bg-indigo-500 animate-bounce [animation-delay:0.2s]"></div>
                  <div className="w-2 h-2 rounded-full bg-violet-500 animate-bounce [animation-delay:0.4s]"></div>
                  <span className="text-xs text-slate-400 font-medium ml-1">Đang tra cứu dữ liệu...</span>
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
                className="flex-1 px-4 py-2.5 bg-slate-50 border border-slate-200 rounded-2xl text-xs sm:text-sm text-slate-800 focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-500/20 focus:border-blue-600 transition-all disabled:opacity-50"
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
