using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiDemo.DTOs.Assistant;
using ApiDemo.DTOs.LeaveRequests;
using ApiDemo.Models;
using ApiDemo.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Services;

public class LocalAssistantFallbackService : ILocalAssistantFallbackService
{
    private readonly ILeaveRequestService _leaveRequestService;
    private readonly IUnitOfWork _uow;

    public LocalAssistantFallbackService(ILeaveRequestService leaveRequestService, IUnitOfWork uow)
    {
        _leaveRequestService = leaveRequestService;
        _uow = uow;
    }

    public ChatResponseDto GenerateResponse(string userMessage, AssistantDataContext context)
    {
        return GenerateResponseAsync(userMessage, context).GetAwaiter().GetResult();
    }

    public async Task<ChatResponseDto> GenerateResponseAsync(string userMessage, AssistantDataContext context)
    {
        try
        {
            var normalized = NormalizeText(userMessage);
            var role = context.Role;

            // ─────────────────────────────────────────────────────────────
            // -1. Nhóm Ngoài Lề: Câu hỏi không thuộc phạm vi HRM (ăn uống, thời tiết, toán...)
            // ─────────────────────────────────────────────────────────────
            if (IsOffTopicQuery(normalized))
            {
                return new ChatResponseDto
                {
                    Reply = "Mình là Trợ lý HRM chuyên hỗ trợ tra cứu quỹ phép, lịch nghỉ và tạo đơn xin nghỉ phép nên chưa hỗ trợ nội dung ngoài công việc này. Bạn có thể chọn nhanh các gợi ý bên dưới nhé!",
                    Mode = "LOCAL_DB",
                    DraftLeaveRequest = null,
                    SuggestedQuestions = GetSuggestedQuestionsForRole(role)
                };
            }

            // ─────────────────────────────────────────────────────────────
            // 0. Nhóm Ưu Tiên: Ý định Xin nghỉ phép / Tạo đơn xin nghỉ
            // ─────────────────────────────────────────────────────────────
            bool isRulesQuery = ContainsAny(normalized, "quy dinh", "chinh sach", "huong dan", "luat", "cach tao don", "cach xin nghi");
            bool hasLeaveIntent = !isRulesQuery && (
                ContainsAny(normalized, "muon nghi", "xin nghi", "tao don", "dang ky nghi", "nghi ngay", "cho toi nghi", "dang ky phep", "cho nghi", "nghi tu", "nghi hom nay", "nghi ngay mai", "nghi phep")
                || (normalized.Contains("nghi") && (normalized.Contains("hom nay") || normalized.Contains("ngay mai") || Regex.IsMatch(userMessage, @"\d{1,2}[/.-]\d{1,2}")))
            );

            if (hasLeaveIntent)
            {
                // 0.0 Kiểm tra nếu người dùng nhập ngày sai định dạng hoặc không tồn tại trên lịch (vd: 31/02/2026, 99/99)
                if (ContainsInvalidDatePattern(userMessage))
                {
                    return new ChatResponseDto
                    {
                        Reply = "⚠️ **Ngày bạn nhập không hợp lệ trên lịch.** Vui lòng nhập đúng định dạng dd/MM/yyyy (ví dụ: 30/11/2026).",
                        Mode = "LOCAL_DB",
                        DraftLeaveRequest = null,
                        SuggestedQuestions = new List<string>
                        {
                            $"Tôi muốn xin nghỉ ngày {DateTime.Today.AddDays(1):dd/MM/yyyy} lý do việc cá nhân",
                            "Tôi còn mấy ngày nghỉ năm nay?",
                            "Xem lịch sử đơn của tôi"
                        },
                        ActionLink = new AssistantActionDto { Label = "Mở Form tạo đơn chi tiết →", Url = "/employee/create-request" }
                    };
                }

                var (parsedStart, parsedEnd, session, reason) = ParseLeaveIntent(userMessage, context.TargetYear);

                // 0.1 Nếu có ý định xin nghỉ nhưng chưa ghi rõ ngày
                if (!parsedStart.HasValue || !parsedEnd.HasValue)
                {
                    return new ChatResponseDto
                    {
                        Reply = "⚡ **Bạn muốn đăng ký nghỉ vào ngày nào?**\n\n" +
                                "Bạn vui lòng nhắn rõ ngày để mình kiểm tra quỹ phép và lập phiếu nháp cho bạn nhé!\n\n" +
                                "**Cú pháp nhắn mẫu:**\n" +
                                "• *\"Tôi muốn xin nghỉ ngày 30/11/2026 lý do việc gia đình\"*\n" +
                                "• *\"Xin nghỉ từ 01/12/2026 đến 03/12/2026 vì đi du lịch\"*\n" +
                                "• *\"Xin nghỉ ngày mai ca sáng do bị cảm cúm\"*",
                        Mode = "LOCAL_DB",
                        SuggestedQuestions = new List<string>
                        {
                            $"Tôi muốn xin nghỉ ngày {DateTime.Today.AddDays(1):dd/MM/yyyy} lý do việc gia đình",
                            $"Xin nghỉ ngày {DateTime.Today.AddDays(2):dd/MM/yyyy} ca sáng",
                            "Tôi còn mấy ngày nghỉ năm nay?"
                        },
                        ActionLink = new AssistantActionDto { Label = "Mở Form tạo đơn chi tiết →", Url = "/employee/create-request" }
                    };
                }

                // 0.2 Kiểm tra nếu ngày xin nghỉ rơi vào quá khứ (nhỏ hơn hôm nay)
                if (parsedStart.Value.Date < DateTime.Today)
                {
                    return new ChatResponseDto
                    {
                        Reply = $"⚠️ **Không thể tạo đơn xin nghỉ cho ngày trong quá khứ ({parsedStart.Value:dd/MM/yyyy}).** Vui lòng chọn từ ngày hôm nay trở đi.",
                        Mode = "LOCAL_DB",
                        DraftLeaveRequest = null,
                        SuggestedQuestions = new List<string>
                        {
                            $"Tôi muốn xin nghỉ ngày {DateTime.Today.AddDays(1):dd/MM/yyyy} lý do việc cá nhân",
                            "Tôi còn mấy ngày nghỉ năm nay?",
                            "Xem lịch sử đơn của tôi"
                        },
                        ActionLink = new AssistantActionDto { Label = "Mở Form tạo đơn chi tiết →", Url = "/employee/create-request" }
                    };
                }

                // 0.3 Đã trích xuất được ngày hợp lệ -> Gọi LeaveRequestService để kiểm tra toàn bộ điều kiện
                var calcDto = new CalculateLeaveDaysDto
                {
                    LeaveTypeId = 1, // Quỹ chung duy nhất
                    UserId = context.UserId,
                    StartDate = parsedStart.Value,
                    EndDate = parsedEnd.Value,
                    Session = session
                };

                var calcResult = await _leaveRequestService.CalculateDaysAsync(calcDto, null);

                // Nếu vi phạm điều kiện nghiệp vụ
                if (!calcResult.CanSubmit)
                {
                    var sbError = new StringBuilder();

                    if (calcResult.IsOverlapping)
                    {
                        sbError.AppendLine("⚠️ **Trùng lịch nghỉ đã có:**");
                        sbError.AppendLine(calcResult.ErrorMessage ?? "Bạn đã có một đơn nghỉ phép khác giao với khoảng thời gian này.");
                        sbError.AppendLine("\nVui lòng kiểm tra lại danh sách đơn của bạn hoặc chọn khoảng thời gian khác.");
                    }
                    else if (calcResult.IsDailyQuotaExceeded)
                    {
                        sbError.AppendLine("⚠️ **Đã hết suất nghỉ phép:**");
                        sbError.AppendLine(calcResult.ErrorMessage ?? "Ngày trong khoảng bạn chọn đã đạt tối đa 3/3 người nghỉ trên toàn công ty.");

                        // Tìm ngày làm việc gần nhất tiếp theo còn trống (< 3 người)
                        var nextAvailable = await FindNextAvailableWorkingDateAsync(parsedEnd.Value.AddDays(1), context.UserId);
                        if (nextAvailable.HasValue)
                        {
                            sbError.AppendLine();
                            sbError.AppendLine($"💡 **Gợi ý ngày trống:** Ngày **{nextAvailable.Value.Date:dd/MM/yyyy}** hiện mới có **{nextAvailable.Value.CurrentCount}/3** người nghỉ (còn suất). Bạn có muốn đăng ký ngày này không?");
                        }
                    }
                    else if (calcResult.IsAnnualLimitExceeded || calcResult.IsOutOfBalance || calcResult.IsExceedingBalance)
                    {
                        sbError.AppendLine("⚠️ **Vượt quá quỹ ngày nghỉ:**");
                        sbError.AppendLine(calcResult.ErrorMessage ?? "Số ngày xin nghỉ vượt quá hạn mức quỹ phép cho phép.");
                        sbError.AppendLine($"\nQuỹ phép hiện tại của bạn còn **{context.AnnualRemainingDays:0.#}** ngày làm việc trong năm {context.TargetYear}.");
                    }
                    else if (calcResult.TotalWorkingDays <= 0)
                    {
                        var holidays = await _uow.Holidays.GetHolidaysInRangeAsync(parsedStart.Value.Date, parsedEnd.Value.Date);
                        var holiday = holidays.FirstOrDefault();
                        string? holidayName = holiday?.Name ?? calcResult.HolidaysEncountered.FirstOrDefault();
                        bool isWeekend = parsedStart.Value.DayOfWeek == DayOfWeek.Saturday || parsedStart.Value.DayOfWeek == DayOfWeek.Sunday;

                        sbError.AppendLine("⚠️ **Không thể tạo đơn nghỉ phép vào ngày không làm việc:**");

                        if (!string.IsNullOrWhiteSpace(holidayName))
                        {
                            sbError.AppendLine($"Khoảng thời gian bạn chọn ({parsedStart.Value:dd/MM/yyyy}) trùng với ngày lễ **{holidayName}**.");
                        }
                        else if (isWeekend)
                        {
                            string dayName = parsedStart.Value.DayOfWeek == DayOfWeek.Saturday ? "Thứ 7" : "Chủ Nhật";
                            sbError.AppendLine($"Ngày bạn chọn ({parsedStart.Value:dd/MM/yyyy}) rơi vào **{dayName}** (ngày nghỉ cuối tuần).");
                        }
                        else
                        {
                            sbError.AppendLine($"Khoảng thời gian bạn chọn ({parsedStart.Value:dd/MM/yyyy} - {parsedEnd.Value:dd/MM/yyyy}) không có ngày làm việc nào.");
                        }

                        // Tìm ngày làm việc hợp lệ gần nhất tiếp theo còn trống (< 3 người)
                        var nextAvailable = await FindNextAvailableWorkingDateAsync(parsedEnd.Value.AddDays(1), context.UserId);
                        if (nextAvailable.HasValue)
                        {
                            sbError.AppendLine();
                            sbError.AppendLine($"💡 **Gợi ý ngày làm việc tiếp theo:** Ngày **{nextAvailable.Value.Date:dd/MM/yyyy}** hiện có **{nextAvailable.Value.CurrentCount}/3** người nghỉ (còn suất). Bạn có muốn đăng ký ngày này không?");
                        }
                    }
                    else
                    {
                        sbError.AppendLine("⚠️ **Đơn xin nghỉ chưa hợp lệ:**");
                        sbError.AppendLine(calcResult.ErrorMessage ?? calcResult.Message);
                    }

                    var suggestedQ = new List<string>
                    {
                        "Tôi còn mấy ngày nghỉ năm nay?",
                        "30 ngày tới ngày nào đã kín 3/3?",
                        "Xem lịch sử đơn của tôi"
                    };

                    return new ChatResponseDto
                    {
                        Reply = sbError.ToString().TrimEnd(),
                        Mode = "LOCAL_DB",
                        DraftLeaveRequest = null,
                        SuggestedQuestions = suggestedQ,
                        ActionLink = new AssistantActionDto { Label = "Mở Form tạo đơn chi tiết →", Url = "/employee/create-request" }
                    };
                }

                // 0.4 Tất cả điều kiện đều HỢP LỆ (CanSubmit == true) -> Lập phiếu nháp DraftLeaveRequest
                int maxConcurrent = await GetMaxConcurrentLeavesInRangeAsync(parsedStart.Value, parsedEnd.Value, context.UserId);
            decimal remAfter = Math.Max(0m, context.AnnualRemainingDays - calcResult.TotalWorkingDays);

            string sessionDesc = session == "Morning" ? "Buổi sáng (0.5 ngày)" :
                                 session == "Afternoon" ? "Buổi chiều (0.5 ngày)" : "Cả ngày";

            string dateRangeDesc = parsedStart.Value.Date == parsedEnd.Value.Date
                ? $"ngày **{parsedStart.Value:dd/MM/yyyy}**"
                : $"từ **{parsedStart.Value:dd/MM/yyyy}** đến **{parsedEnd.Value:dd/MM/yyyy}**";

            string suggestedReason = string.IsNullOrWhiteSpace(reason) ? "Nghỉ phép cá nhân" : reason;

            var draft = new AssistantLeaveDraftDto
            {
                StartDate = parsedStart.Value.ToString("yyyy-MM-dd"),
                EndDate = parsedEnd.Value.ToString("yyyy-MM-dd"),
                Session = session,
                RequestedDays = calcResult.TotalWorkingDays,
                RemainingDaysBefore = context.AnnualRemainingDays,
                RemainingDaysAfter = remAfter,
                MaxConcurrentCountInRange = maxConcurrent,
                SuggestedReason = suggestedReason,
                CanSubmit = true
            };

            var sbSuccess = new StringBuilder();
            sbSuccess.AppendLine("✨ **Kiểm tra điều kiện thành công!**");
            sbSuccess.AppendLine($"Thời gian {dateRangeDesc} ({sessionDesc}) hoàn toàn hợp lệ:");
            sbSuccess.AppendLine($"• **Số ngày tính phép:** **{calcResult.TotalWorkingDays:0.#}** ngày làm việc (đã trừ cuối tuần & ngày lễ).");
            sbSuccess.AppendLine($"• **Suất nghỉ:** Hiện có **{maxConcurrent}/3** người nghỉ (còn suất).");
            sbSuccess.AppendLine($"• **Quỹ phép dự kiến:** Còn **{remAfter:0.#} / 12** ngày sau khi đơn được duyệt.");
            sbSuccess.AppendLine();
            sbSuccess.AppendLine("Mình đã lập sẵn **Phiếu nháp xin nghỉ phép** bên dưới. Bạn vui lòng kiểm tra lý do và bấm **'Xác nhận gửi đơn'** để nộp chính thức nhé!");

            return new ChatResponseDto
            {
                Reply = sbSuccess.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                DraftLeaveRequest = draft,
                SuggestedQuestions = new List<string>
                {
                    "Tôi còn mấy ngày nghỉ năm nay?",
                    "Xem lịch sử đơn của tôi",
                    "Các ngày lễ sắp tới?"
                },
                ActionLink = new AssistantActionDto
                {
                    Label = "Mở Form tạo đơn chi tiết →",
                    Url = $"/employee/create-request?startDate={draft.StartDate}&endDate={draft.EndDate}&session={draft.Session}&reason={Uri.EscapeDataString(suggestedReason)}"
                }
            };
        }

        // ─────────────────────────────────────────────────────────────
        // 1. Nhóm 1: Hỏi số ngày nghỉ còn lại / quỹ phép
        // ─────────────────────────────────────────────────────────────
        if (ContainsAny(normalized, "con may ngay", "quy phep", "da nghi", "bao nhieu ngay", "so du", "con bao nhieu", "so ngay con", "ngay phep", "quy nghi", "con lai"))
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Xin chào **{context.FullName}**! Dưới đây là thông tin quỹ ngày nghỉ năm **{context.TargetYear}** của bạn:");
            if (!context.IsBalanceInitialized)
            {
                sb.AppendLine("⚠️ *Quỹ phép năm nay của bạn chưa được khởi tạo. Vui lòng liên hệ Admin/HR để được cấp mới.*");
            }
            else
            {
                sb.AppendLine($"• **Tổng hạn mức cấp:** {context.AnnualTotalDays:0.#} ngày");
                sb.AppendLine($"• **Đã sử dụng (Approved):** {context.AnnualUsedDays:0.#} ngày");
                sb.AppendLine($"• **Đang chờ duyệt (Pending):** {context.AnnualPendingDays:0.#} ngày");
                sb.AppendLine($"• **Số ngày nghỉ còn lại:** **{context.AnnualRemainingDays:0.#}** ngày làm việc");
                sb.AppendLine();
                sb.AppendLine("*Lưu ý: Hạn mức 12 ngày áp dụng chung cho mọi lý do xin nghỉ trong năm.*");
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role),
                ActionLink = context.AnnualRemainingDays > 0
                    ? new AssistantActionDto { Label = "Tạo đơn xin nghỉ ngay →", Url = "/employee/create-request" }
                    : null
            };
        }

        // ─────────────────────────────────────────────────────────────
        // 2. Nhóm 2: Hỏi lịch sử / trạng thái đơn của tôi
        // ─────────────────────────────────────────────────────────────
        if (ContainsAny(normalized, "don cua toi", "trang thai don", "lich su", "duoc duyet chua", "don xin nghi", "xem don", "ket qua don"))
        {
            var sb = new StringBuilder();
            if (context.RecentPersonalRequests.Count == 0)
            {
                sb.AppendLine($"Bạn hiện **chưa có đơn xin nghỉ phép nào** trong hệ thống.");
            }
            else
            {
                sb.AppendLine($"📋 **5 đơn xin nghỉ gần nhất của bạn ({context.FullName}):**");
                foreach (var req in context.RecentPersonalRequests)
                {
                    string statusIcon = req.Status == "Approved" ? "✅ Đã duyệt" :
                                        req.Status == "Pending" ? "⏳ Chờ duyệt" :
                                        req.Status == "Rejected" ? "❌ Từ chối" : "🚫 Đã hủy";

                    sb.AppendLine($"• **Đơn #{req.Id}** ({req.StartDate} → {req.EndDate}, {req.TotalDays:0.#} ngày): {statusIcon}");
                    sb.AppendLine($"  - Lý do: *{req.Reason}*");
                    if (!string.IsNullOrWhiteSpace(req.ReviewNote))
                    {
                        sb.AppendLine($"  - Ghi chú: _{req.ReviewNote}_");
                    }
                }
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role),
                ActionLink = new AssistantActionDto { Label = "Xem toàn bộ lịch sử đơn →", Url = "/employee/my-requests" }
            };
        }

        // ─────────────────────────────────────────────────────────────
        // 3. Nhóm 3: Hỏi ngày đã kín 3 người nghỉ / ngày nào nghỉ được
        // ─────────────────────────────────────────────────────────────
        if (ContainsAny(normalized, "kin lich", "day", "3 nguoi", "trung", "ngay nao nghi duoc", "kin 3/3", "suat nghi", "het cho", "trung lich"))
        {
            var sb = new StringBuilder();
            if (context.FullyBookedDatesNext30Days.Count > 0)
            {
                sb.AppendLine("⚠️ **Các ngày đã đạt giới hạn tối đa 3/3 người nghỉ trong 30 ngày tới:**");
                foreach (var d in context.FullyBookedDatesNext30Days)
                {
                    sb.AppendLine($"• Ngày {d} — *Đã khóa đăng ký*");
                }
                sb.AppendLine();
                sb.AppendLine("*Theo quy định công ty, bạn không thể chọn trùng các ngày này khi tạo đơn.*");
            }
            else
            {
                sb.AppendLine("✨ **Tin vui!** Trong 30 ngày tới, hiện tại **chưa có ngày làm việc nào đạt giới hạn 3/3 người nghỉ**.");
                sb.AppendLine("Bạn hoàn toàn có thể chủ động lựa chọn ngày phù hợp để gửi đơn xin nghỉ.");
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role),
                ActionLink = new AssistantActionDto { Label = "Tạo đơn xin nghỉ ngay →", Url = "/employee/create-request" }
            };
        }

        // ─────────────────────────────────────────────────────────────
        // 4. Nhóm 4: Hỏi các ngày nghỉ Lễ sắp tới
        // ─────────────────────────────────────────────────────────────
        if (ContainsAny(normalized, "ngay le", "nghi le", "lich le", "dip le", "ngay nghi le"))
        {
            var sb = new StringBuilder();
            if (context.UpcomingHolidays.Count == 0)
            {
                sb.AppendLine($"Trong năm **{context.TargetYear}** hiện không còn ngày nghỉ lễ nào sắp tới.");
            }
            else
            {
                sb.AppendLine($"🎉 **Danh sách các ngày nghỉ Lễ sắp tới (Năm {context.TargetYear}):**");
                foreach (var h in context.UpcomingHolidays)
                {
                    sb.AppendLine($"• **{h.Name}**: Ngày {h.Date}" + (!string.IsNullOrWhiteSpace(h.Note) ? $" *({h.Note})*" : ""));
                }
                sb.AppendLine();
                sb.AppendLine("*Hệ thống tự động loại trừ các ngày này khi tính số ngày phép phải trừ.*");
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role),
                ActionLink = new AssistantActionDto { Label = "Xem lịch phòng ban →", Url = "/manager/team-calendar" }
            };
        }

        // ─────────────────────────────────────────────────────────────
        // 5. Nhóm 5: Hỏi ai đang nghỉ hôm nay
        // ─────────────────────────────────────────────────────────────
        if (ContainsAny(normalized, "hom nay ai nghi", "ai nghi hom nay", "nghi hom nay", "ai vang mat"))
        {
            var sb = new StringBuilder();
            if (role == UserRoles.Employee)
            {
                sb.AppendLine("🔒 **Thông tin bảo mật:** Vì lý do bảo mật thông tin nhân sự nội bộ, danh sách đồng nghiệp nghỉ hôm nay chỉ dành riêng cho **Quản lý (Manager)** và **Nhân sự (HR/Admin)**.");
                sb.AppendLine("Bạn có thể kiểm tra danh sách các ngày đã kín lịch 3/3 người nghỉ bằng cách hỏi: *'30 ngày tới ngày nào đã kín 3/3?'*");
            }
            else if (role == UserRoles.Manager)
            {
                if (context.ManagerDepartmentOnLeaveToday.Count == 0)
                {
                    sb.AppendLine($"Hôm nay phòng ban **{context.DepartmentName}** có đầy đủ quân số, **không có nhân sự nào vắng mặt**.");
                }
                else
                {
                    sb.AppendLine($"👥 **Nhân sự phòng ban {context.DepartmentName} nghỉ hôm nay ({context.ManagerDepartmentOnLeaveToday.Count} người):**");
                    foreach (var name in context.ManagerDepartmentOnLeaveToday)
                    {
                        sb.AppendLine($"• **{name}**");
                    }
                }
            }
            else
            {
                if (context.CompanyOnLeaveToday.Count == 0)
                {
                    sb.AppendLine("Hôm nay toàn công ty **không có nhân sự nào nghỉ phép**.");
                }
                else
                {
                    sb.AppendLine($"👥 **Toàn công ty có {context.CompanyOnLeaveToday.Count} nhân sự đang nghỉ phép hôm nay:**");
                    foreach (var emp in context.CompanyOnLeaveToday)
                    {
                        sb.AppendLine($"• **{emp.EmployeeName}** ({emp.Department})");
                    }
                }
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role),
                ActionLink = new AssistantActionDto { Label = "Xem Lịch nghỉ phòng ban →", Url = "/manager/team-calendar" }
            };
        }

        // ─────────────────────────────────────────────────────────────
        // 6. Nhóm 6: Hỏi đơn đang chờ duyệt
        // ─────────────────────────────────────────────────────────────
        if (ContainsAny(normalized, "cho duyet", "can duyet", "chua duyet", "bao nhieu don cho"))
        {
            var sb = new StringBuilder();
            if (role == UserRoles.Employee)
            {
                sb.AppendLine($"Hiện tại bạn có **{context.AnnualPendingDays:0.#}** ngày nghỉ đang trong trạng thái chờ quản lý phê duyệt.");
                sb.AppendLine("Bạn có thể theo dõi chi tiết trong mục *Lịch sử đơn của tôi*.");
            }
            else if (role == UserRoles.Manager)
            {
                if (context.ManagerPendingRequestsCount == 0)
                {
                    sb.AppendLine($"Phòng ban **{context.DepartmentName}** hiện **không có đơn nào đang chờ duyệt**.");
                }
                else
                {
                    sb.AppendLine($"🔔 **Phòng ban {context.DepartmentName} có {context.ManagerPendingRequestsCount} đơn đang chờ bạn phê duyệt:**");
                    foreach (var req in context.ManagerPendingRequests.Take(5))
                    {
                        sb.AppendLine($"• **{req.EmployeeName}** (Đơn #{req.RequestId}, {req.StartDate} → {req.EndDate}, {req.TotalDays:0.#} ngày)");
                        sb.AppendLine($"  - Lý do: *{req.Reason}*");
                    }
                }
            }
            else
            {
                if (context.CompanyPendingRequestsCount == 0)
                {
                    sb.AppendLine("Toàn hệ thống hiện **không có đơn xin nghỉ nào chờ duyệt**.");
                }
                else
                {
                    sb.AppendLine($"🔔 **Toàn công ty hiện có {context.CompanyPendingRequestsCount} đơn xin nghỉ đang chờ duyệt:**");
                    foreach (var req in context.CompanyRecentPendingRequests.Take(5))
                    {
                        sb.AppendLine($"• **{req.EmployeeName}** - {req.Department} (Đơn #{req.RequestId}, {req.StartDate} → {req.EndDate}, {req.TotalDays:0.#} ngày)");
                    }
                }
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role),
                ActionLink = (role == UserRoles.Manager || role == UserRoles.Admin || role == UserRoles.HR)
                    ? new AssistantActionDto { Label = "Mở trang Duyệt đơn →", Url = "/manager/pending-approvals" }
                    : new AssistantActionDto { Label = "Xem lịch sử đơn của tôi →", Url = "/employee/my-requests" }
            };
        }

        // ─────────────────────────────────────────────────────────────
        // 7. Nhóm 7: Hỏi quy định nghỉ phép / cách tạo đơn
        // ─────────────────────────────────────────────────────────────
        if (ContainsAny(normalized, "quy dinh", "luat", "toi da", "cach xin nghi", "12 ngay", "huong dan", "chinh sach", "cach tao don"))
        {
            var sb = new StringBuilder();
            sb.AppendLine("📖 **Tóm tắt Quy định Nghỉ phép Công ty:**");
            sb.AppendLine("1. **Hạn mức duy nhất:** Tối đa **12 ngày làm việc/năm** cho mỗi nhân sự, áp dụng chung cho mọi lý do (ốm đau, việc riêng, du lịch...).");
            sb.AppendLine("2. **Tính ngày thông minh:** Tự động **loại trừ Thứ 7, Chủ Nhật** và các ngày **nghỉ Lễ** nhà nước; hỗ trợ nghỉ nửa ngày (0.5 ngày).");
            sb.AppendLine("3. **Chống quá tải:** Giới hạn tối đa **3 nhân sự nghỉ cùng 1 ngày làm việc** trên toàn hệ thống.");
            sb.AppendLine("4. **Bắt buộc nhập lý do:** Lý do xin nghỉ phải có độ dài từ **5 ký tự trở lên**.");

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role),
                ActionLink = new AssistantActionDto { Label = "Tạo đơn xin nghỉ ngay →", Url = "/employee/create-request" }
            };
        }

        // ─────────────────────────────────────────────────────────────
        // Mặc định: Không khớp từ khóa -> Phản hồi phạm vi lịch sự
        // ─────────────────────────────────────────────────────────────
        return new ChatResponseDto
        {
            Reply = "Mình là Trợ lý HRM chuyên hỗ trợ tra cứu quỹ phép, lịch nghỉ và tạo đơn xin nghỉ phép nên chưa hỗ trợ nội dung ngoài công việc này. Bạn có thể chọn nhanh các gợi ý bên dưới nhé!",
            Mode = "LOCAL_DB",
            DraftLeaveRequest = null,
            SuggestedQuestions = GetSuggestedQuestionsForRole(role)
        };
    }
    catch (Exception)
    {
        return new ChatResponseDto
        {
            Reply = "Mình là Trợ lý HRM chuyên hỗ trợ tra cứu quỹ phép, lịch nghỉ và tạo đơn xin nghỉ phép. Bạn vui lòng thử lại hoặc chọn một trong các câu hỏi gợi ý bên dưới nhé!",
            Mode = "LOCAL_DB",
            DraftLeaveRequest = null,
            SuggestedQuestions = GetSuggestedQuestionsForRole(context.Role)
        };
    }
}

    // ─────────────────────────────────────────────────────────────
    // Helper Methods
    // ─────────────────────────────────────────────────────────────

    private static (DateTime? StartDate, DateTime? EndDate, string Session, string? Reason) ParseLeaveIntent(string userMessage, int defaultYear)
    {
        var normalized = NormalizeText(userMessage);

        // 1. Ca nghỉ (Session)
        string session = "FullDay";
        if (Regex.IsMatch(normalized, @"\b(ca\s*sang|buoi\s*sang|nua\s*ngay\s*sang)\b"))
            session = "Morning";
        else if (Regex.IsMatch(normalized, @"\b(ca\s*chieu|buoi\s*chieu|nua\s*ngay\s*chieu)\b"))
            session = "Afternoon";

        // 2. Lý do xin nghỉ (Reason)
        string? reason = null;
        var reasonMatch = Regex.Match(userMessage, @"(?:lý\s*do|ly\s*do|vì|vi|do|bị|bi|để|de)\s*[:\-–]?\s*(.+)$", RegexOptions.IgnoreCase);
        if (reasonMatch.Success)
        {
            var rawReason = reasonMatch.Groups[1].Value.Trim().TrimEnd('.', '!', ';', ',');
            if (rawReason.Length > 0)
            {
                reason = char.ToUpper(rawReason[0]) + rawReason.Substring(1);
            }
        }

        // 3. Khoảng ngày: "từ d1 đến d2" hoặc "d1 - d2"
        var rangeMatch = Regex.Match(userMessage, @"(?:từ|tu)?\s*(\d{1,2}[/.-]\d{1,2}(?:[/.-]\d{2,4})?)\s*(?:đến|den|tới|toi|[-–])\s*(\d{1,2}[/.-]\d{1,2}(?:[/.-]\d{2,4})?)", RegexOptions.IgnoreCase);
        if (rangeMatch.Success)
        {
            var d1 = ParseDateString(rangeMatch.Groups[1].Value, defaultYear);
            var d2 = ParseDateString(rangeMatch.Groups[2].Value, defaultYear);
            if (d1.HasValue && d2.HasValue)
            {
                if (d1.Value <= d2.Value)
                    return (d1.Value, d2.Value, session, reason);
                else
                    return (d2.Value, d1.Value, session, reason);
            }
        }

        // 4. Ngày tương đối: "hôm nay", "ngày mai", "ngày kia"
        if (Regex.IsMatch(normalized, @"\b(hom\s*nay)\b"))
        {
            var d = DateTime.Today;
            return (d, d, session, reason);
        }
        if (Regex.IsMatch(normalized, @"\b(ngay\s*mai|mai)\b"))
        {
            var d = DateTime.Today.AddDays(1);
            return (d, d, session, reason);
        }
        if (Regex.IsMatch(normalized, @"\b(ngay\s*kia)\b"))
        {
            var d = DateTime.Today.AddDays(2);
            return (d, d, session, reason);
        }

        // 5. Ngày đơn: "30/11/2026", "30-11-2026", "30/11"
        var singleMatch = Regex.Match(userMessage, @"\b(\d{1,2})[/.-](\d{1,2})(?:[/.-](\d{2,4}))?\b");
        if (singleMatch.Success)
        {
            var d = ParseDateString(singleMatch.Value, defaultYear);
            if (d.HasValue)
            {
                return (d.Value, d.Value, session, reason);
            }
        }

        return (null, null, session, reason);
    }

    private static DateTime? ParseDateString(string s, int defaultYear)
    {
        var parts = s.Split(new[] { '/', '.', '-' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2)
        {
            if (int.TryParse(parts[0], out int day) && int.TryParse(parts[1], out int month))
            {
                try { return new DateTime(defaultYear, month, day); } catch { return null; }
            }
        }
        else if (parts.Length == 3)
        {
            if (int.TryParse(parts[0], out int day) && int.TryParse(parts[1], out int month) && int.TryParse(parts[2], out int year))
            {
                if (year < 100) year += 2000;
                try { return new DateTime(year, month, day); } catch { return null; }
            }
        }
        return null;
    }

    private async Task<(DateTime Date, int CurrentCount)?> FindNextAvailableWorkingDateAsync(DateTime fromDate, int userId)
    {
        var checkEnd = fromDate.AddDays(30);
        var holidays = await _uow.Holidays.GetHolidaysInRangeAsync(fromDate, checkEnd);

        for (var candidate = fromDate.Date; candidate <= checkEnd; candidate = candidate.AddDays(1))
        {
            if (candidate.DayOfWeek == DayOfWeek.Saturday || candidate.DayOfWeek == DayOfWeek.Sunday) continue;
            bool isHol = holidays.Any(h => (h.Year.HasValue && h.Date.Date == candidate) ||
                                          (!h.Year.HasValue && h.Date.Day == candidate.Day && h.Date.Month == candidate.Month));
            if (isHol) continue;

            var cnt = await _uow.Context.LeaveRequests
                .AsNoTracking()
                .Where(r => r.UserId != userId &&
                            (r.Status == "Approved" || r.Status == "Pending") &&
                            r.StartDate.Date <= candidate && r.EndDate.Date >= candidate)
                .Select(r => r.UserId)
                .Distinct()
                .CountAsync();

            if (cnt < 3)
            {
                return (candidate, cnt);
            }
        }

        return null;
    }

    private async Task<int> GetMaxConcurrentLeavesInRangeAsync(DateTime startDate, DateTime endDate, int userId)
    {
        int max = 0;
        var otherReqs = await _uow.Context.LeaveRequests
            .AsNoTracking()
            .Where(r => r.UserId != userId &&
                        (r.Status == "Approved" || r.Status == "Pending") &&
                        r.StartDate.Date <= endDate.Date &&
                        r.EndDate.Date >= startDate.Date)
            .ToListAsync();

        for (var d = startDate.Date; d <= endDate.Date; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday) continue;
            var cnt = otherReqs
                .Where(r => r.StartDate.Date <= d && r.EndDate.Date >= d)
                .Select(r => r.UserId)
                .Distinct()
                .Count();

            if (cnt > max) max = cnt;
        }

        return max;
    }

    private static List<string> GetSuggestedQuestionsForRole(string role)
    {
        if (role == UserRoles.Manager || role == UserRoles.Admin || role == UserRoles.HR)
        {
            return new List<string>
            {
                "Có bao nhiêu đơn đang chờ duyệt?",
                "Hôm nay có ai đang nghỉ?",
                "30 ngày tới ngày nào đã kín 3/3?"
            };
        }

        return new List<string>
        {
            $"Tôi muốn xin nghỉ ngày {DateTime.Today.AddDays(2):dd/MM/yyyy} lý do việc gia đình",
            "Tôi còn mấy ngày nghỉ năm nay?",
            "30 ngày tới ngày nào đã kín 3/3?"
        };
    }

    private static string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var normalizedString = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }

        var result = stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        result = result.Replace('đ', 'd').Replace('Đ', 'D');
        return Regex.Replace(result, @"\s+", " ");
    }

    private static bool ContainsAny(string text, params string[] phrases)
    {
        return phrases.Any(p => text.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsOffTopicQuery(string normalized)
    {
        return ContainsAny(normalized,
            "an gi", "mon gi", "an trua", "an toi", "an sang", "uong gi",
            "1 + 1", "1+1", "2 + 2", "2+2", "toan hoc", "giai toan",
            "viet tho", "lam tho", "hat", "bai hat", "ca si",
            "thoi tiet", "troi mua", "troi nang", "nhiet do",
            "ke chuyen", "hai huoc", "truyen cuoi", "choi game",
            "ban la ai", "ai tao ra ban", "ten gi", "may bay", "bong da", "the thao");
    }

    private static bool ContainsInvalidDatePattern(string userMessage)
    {
        var matches = Regex.Matches(userMessage, @"\b(\d{1,2})[/.-](\d{1,2})(?:[/.-](\d{2,4}))?\b");
        if (matches.Count == 0) return false;

        foreach (Match m in matches)
        {
            var parts = m.Value.Split(new[] { '/', '.', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2)
            {
                if (int.TryParse(parts[0], out int d) && int.TryParse(parts[1], out int mo))
                {
                    if (mo < 1 || mo > 12 || d < 1 || d > 31) return true;
                    // Thử kiểm tra tính hợp lệ trong năm hiện tại
                    bool valid = DateTime.TryParseExact($"{d:D2}/{mo:D2}/{DateTime.Today.Year}", "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
                    if (!valid) return true;
                }
            }
            else if (parts.Length == 3)
            {
                if (int.TryParse(parts[0], out int d) && int.TryParse(parts[1], out int mo) && int.TryParse(parts[2], out int y))
                {
                    if (y < 100) y += 2000;
                    if (mo < 1 || mo > 12 || d < 1 || d > 31) return true;
                    bool valid = DateTime.TryParseExact($"{d:D2}/{mo:D2}/{y:D4}", "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
                    if (!valid) return true;
                }
            }
        }

        return false;
    }
}
