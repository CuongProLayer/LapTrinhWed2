import React, { useState, useEffect } from 'react';
import { leaveApi } from '../../api/leaveApi';
import { ChevronLeft, ChevronRight, Users, Calendar as CalendarIcon, UserCheck } from 'lucide-react';
import toast from 'react-hot-toast';

export const TeamCalendar = () => {
  const [currentDate, setCurrentDate] = useState(new Date());
  const [leaveRequests, setLeaveRequests] = useState([]);
  const [loading, setLoading] = useState(true);

  const year = currentDate.getFullYear();
  const month = currentDate.getMonth(); // 0-indexed

  useEffect(() => {
    fetchApprovedRequests();
  }, [year, month]);

  const fetchApprovedRequests = async () => {
    setLoading(true);
    try {
      const res = await leaveApi.getRequests({
        fromDate: new Date(year, month, 1).toISOString(),
        toDate: new Date(year, month + 1, 0).toISOString(),
        pageSize: 200,
      });
      const all = res.items || res.data || [];
      // Lấy các đơn Approved và Pending đang có hiệu lực để kiểm soát giới hạn 3 người/ngày
      setLeaveRequests(all.filter((r) => r.status === 'Approved' || r.status === 'Pending'));
    } catch (err) {
      toast.error('Lỗi khi tải lịch nghỉ phòng ban.');
    } finally {
      setLoading(false);
    }
  };

  const prevMonth = () => setCurrentDate(new Date(year, month - 1, 1));
  const nextMonth = () => setCurrentDate(new Date(year, month + 1, 1));

  // Calendar matrix generation
  const daysInMonth = new Date(year, month + 1, 0).getDate();
  const firstDayIndex = new Date(year, month, 1).getDay(); // 0 = Sunday

  const days = [];
  for (let i = 0; i < firstDayIndex; i++) {
    days.push(null);
  }
  for (let d = 1; d <= daysInMonth; d++) {
    days.push(d);
  }

  // Get employees on leave for a specific day
  const getEmployeesForDay = (day) => {
    if (!day) return [];
    const target = new Date(year, month, day);

    return leaveRequests.filter((r) => {
      const s = new Date(r.startDate);
      const e = new Date(r.endDate);
      s.setHours(0, 0, 0, 0);
      e.setHours(23, 59, 59, 999);
      return target >= s && target <= e;
    });
  };

  const monthNames = [
    'Tháng 1', 'Tháng 2', 'Tháng 3', 'Tháng 4', 'Tháng 5', 'Tháng 6',
    'Tháng 7', 'Tháng 8', 'Tháng 9', 'Tháng 10', 'Tháng 11', 'Tháng 12'
  ];

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-800 tracking-tight">Lịch nghỉ phòng ban</h1>
          <p className="text-sm text-slate-500 mt-1">
            Theo dõi nhân sự vắng mặt theo từng ngày để điều phối công việc và tránh duyệt trùng lịch.
          </p>
        </div>

        {/* Month Navigation */}
        <div className="flex items-center gap-3 bg-white p-1.5 rounded-2xl border border-slate-200 shadow-xs">
          <button
            onClick={prevMonth}
            className="p-2 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
          >
            <ChevronLeft className="w-5 h-5 text-slate-600" />
          </button>
          <span className="font-bold text-slate-800 text-sm px-3 whitespace-nowrap">
            {monthNames[month]} {year}
          </span>
          <button
            onClick={nextMonth}
            className="p-2 hover:bg-slate-100 rounded-xl transition-colors cursor-pointer"
          >
            <ChevronRight className="w-5 h-5 text-slate-600" />
          </button>
        </div>
      </div>

      {/* Calendar Grid */}
      <div className="bg-white rounded-3xl border border-slate-100 overflow-hidden shadow-xs">
        {/* Day names header */}
        <div className="grid grid-cols-7 bg-slate-50/80 border-b border-slate-100 text-center py-3 text-xs font-bold uppercase tracking-wider text-slate-400">
          <div className="text-rose-500">CN</div>
          <div>Thứ 2</div>
          <div>Thứ 3</div>
          <div>Thứ 4</div>
          <div>Thứ 5</div>
          <div>Thứ 6</div>
          <div className="text-blue-500">Thứ 7</div>
        </div>

        {/* Calendar cells */}
        <div className="grid grid-cols-7 auto-rows-fr divide-x divide-y divide-slate-100 border-b border-slate-100">
          {days.map((day, idx) => {
            if (!day) {
              return <div key={`empty-${idx}`} className="bg-slate-50/30 min-h-[110px]" />;
            }

            const dayLeaves = getEmployeesForDay(day);
            const isWeekend = (idx % 7 === 0) || (idx % 7 === 6);
            const isToday =
              day === new Date().getDate() &&
              month === new Date().getMonth() &&
              year === new Date().getFullYear();

            return (
              <div
                key={`day-${day}`}
                className={`min-h-[110px] p-2 sm:p-2.5 transition-colors flex flex-col justify-between ${
                  isToday ? 'bg-blue-50/30 ring-1 ring-blue-500 inset-0' : isWeekend ? 'bg-slate-50/40' : 'bg-white hover:bg-slate-50/50'
                }`}
              >
                <div className="flex items-center justify-between">
                  <span
                    className={`text-xs font-bold w-6 h-6 rounded-full flex items-center justify-center ${
                      isToday
                        ? 'bg-blue-600 text-white'
                        : isWeekend
                        ? 'text-slate-400'
                        : 'text-slate-700'
                    }`}
                  >
                    {day}
                  </span>

                  {dayLeaves.length > 0 && (
                    dayLeaves.length >= 3 ? (
                      <span
                        className="text-[10px] font-bold px-1.5 py-0.5 bg-rose-600 text-white rounded-md flex items-center gap-1 shadow-xs animate-pulse"
                        title="Đã đạt giới hạn tối đa 3 người nghỉ trong ngày này"
                      >
                        Đầy ({dayLeaves.length}/3)
                      </span>
                    ) : (
                      <span className="text-[10px] font-bold px-1.5 py-0.5 bg-rose-100 text-rose-700 rounded-md">
                        {dayLeaves.length}/3 nghỉ
                      </span>
                    )
                  )}
                </div>

                <div className="mt-1.5 space-y-1 overflow-y-auto max-h-[85px]">
                  {dayLeaves.slice(0, 3).map((leave) => (
                    <div
                      key={leave.id}
                      className="px-2 py-1 bg-amber-50 border border-amber-200/60 rounded-lg text-[11px] font-medium text-amber-900 truncate"
                      title={`${leave.employeeName}: ${leave.reason || 'Nghỉ phép'} - ${leave.session}`}
                    >
                      <span className="font-bold">{leave.employeeName}</span> ({leave.session === 'FullDay' ? 'Cả ngày' : leave.session === 'Morning' ? 'Sáng' : 'Chiều'})
                    </div>
                  ))}
                  {dayLeaves.length > 3 && (
                    <span className="text-[10px] text-slate-400 font-semibold pl-1 block">
                      +{dayLeaves.length - 3} người khác
                    </span>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      </div>
    </div>
  );
};
