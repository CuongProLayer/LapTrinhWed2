using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiDemo.DTOs.Assistant;
using ApiDemo.Models;

namespace ApiDemo.Services;

public class LocalAssistantFallbackService : ILocalAssistantFallbackService
{
    public ChatResponseDto GenerateResponse(string userMessage, AssistantDataContext context)
    {
        var normalized = NormalizeText(userMessage);
        var role = context.Role;

        // 1. Nhóm 1: Hỏi số ngày nghỉ còn lại / quỹ phép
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

        // 2. Nhóm 2: Hỏi lịch sử / trạng thái đơn của tôi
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

        // 3. Nhóm 3: Hỏi ngày đã kín 3 người nghỉ / ngày nào nghỉ được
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
                ActionLink = new AssistantActionDto { Label = "Tạo đơn xin nghỉ →", Url = "/employee/create-request" }
            };
        }

        // 4. Nhóm 4: Hỏi ngày lễ
        if (ContainsAny(normalized, "ngay le", "nghi le", "holiday", "tet", "le sap toi", "cac ngay le"))
        {
            var sb = new StringBuilder();
            if (context.UpcomingHolidays.Count > 0)
            {
                sb.AppendLine($"🎌 **Các ngày nghỉ Lễ sắp tới trong năm {context.TargetYear}:**");
                foreach (var h in context.UpcomingHolidays)
                {
                    sb.AppendLine($"• **{h.Date}:** {h.Name}" + (!string.IsNullOrWhiteSpace(h.Note) ? $" ({h.Note})" : ""));
                }
                sb.AppendLine();
                sb.AppendLine("*Lưu ý: Các ngày lễ rơi vào khoảng thời gian bạn xin nghỉ sẽ tự động KHÔNG bị trừ vào quỹ 12 ngày phép.*");
            }
            else
            {
                sb.AppendLine($"Không có ngày lễ nào sắp tới trong danh mục năm {context.TargetYear}.");
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role)
            };
        }

        // 5. Nhóm 5: Hỏi ai đang nghỉ hôm nay
        if (ContainsAny(normalized, "hom nay", "ai nghi", "vang mat", "ai vang", "nghi hom nay"))
        {
            var sb = new StringBuilder();
            if (role == UserRoles.Employee)
            {
                sb.AppendLine("🔒 **Thông tin bảo mật:** Vì lý do bảo mật thông tin nhân sự nội bộ, danh sách đồng nghiệp nghỉ hôm nay chỉ dành riêng cho **Quản lý (Manager)** và **Nhân sự (HR/Admin)**.");
                sb.AppendLine("Bạn có thể tra cứu số dư phép cá nhân, lịch sử đơn của mình hoặc các ngày nghỉ Lễ sắp tới.");
            }
            else if (role == UserRoles.Manager)
            {
                sb.AppendLine($"👥 **Nhân sự phòng ban [{context.DepartmentName}] đang nghỉ hôm nay ({DateTime.Today:dd/MM/yyyy}):**");
                if (context.ManagerDepartmentOnLeaveToday.Count == 0)
                {
                    sb.AppendLine("• Không có nhân sự nào trong phòng ban đang nghỉ hôm nay. Quân số đi làm đầy đủ!");
                }
                else
                {
                    foreach (var name in context.ManagerDepartmentOnLeaveToday)
                    {
                        sb.AppendLine($"• {name} (Nghỉ phép có hưởng lương)");
                    }
                }
            }
            else // Admin / HR
            {
                sb.AppendLine($"👥 **Nhân sự toàn công ty đang nghỉ hôm nay ({DateTime.Today:dd/MM/yyyy}):**");
                if (context.CompanyOnLeaveToday.Count == 0)
                {
                    sb.AppendLine("• Hôm nay toàn bộ nhân viên các phòng ban đều đi làm đầy đủ.");
                }
                else
                {
                    foreach (var emp in context.CompanyOnLeaveToday)
                    {
                        sb.AppendLine($"• **{emp.EmployeeName}** — Phòng ban: *{emp.Department}*");
                    }
                }
            }

            return new ChatResponseDto
            {
                Reply = sb.ToString().TrimEnd(),
                Mode = "LOCAL_DB",
                SuggestedQuestions = GetSuggestedQuestionsForRole(role)
            };
        }

        // 6. Nhóm 6: Hỏi đơn chờ duyệt
        if (ContainsAny(normalized, "cho duyet", "can duyet", "duyet don", "don pending", "don moi"))
        {
            var sb = new StringBuilder();
            if (role == UserRoles.Employee)
            {
                sb.AppendLine($"Bạn đang có **{context.AnnualPendingDays:0.#} ngày nghỉ** đang ở trạng thái chờ duyệt (Pending).");
                var pendingReqs = context.RecentPersonalRequests.Where(r => r.Status == "Pending").ToList();
                if (pendingReqs.Count > 0)
                {
                    sb.AppendLine("Danh sách đơn của bạn đang chờ phê duyệt:");
                    foreach (var r in pendingReqs)
                    {
                        sb.AppendLine($"• Đơn #{r.Id} ({r.StartDate} → {r.EndDate}, {r.TotalDays:0.#} ngày) - Lý do: *{r.Reason}*");
                    }
                }
                else
                {
                    sb.AppendLine("Bạn không có đơn nào đang chờ duyệt.");
                }
            }
            else if (role == UserRoles.Manager)
            {
                sb.AppendLine($"📥 **Phòng ban [{context.DepartmentName}] hiện có {context.ManagerPendingRequestsCount} đơn chờ bạn duyệt:**");
                if (context.ManagerPendingRequests.Count > 0)
                {
                    foreach (var r in context.ManagerPendingRequests)
                    {
                        sb.AppendLine($"• **{r.EmployeeName}** (Đơn #{r.RequestId}): {r.StartDate} → {r.EndDate} ({r.TotalDays:0.#} ngày) — Lý do: *{r.Reason}*");
                    }
                }
                else
                {
                    sb.AppendLine("Hiện tại không có đơn nào đang tồn đọng.");
                }
            }
            else // Admin / HR
            {
                sb.AppendLine($"📥 **Toàn công ty hiện có {context.CompanyPendingRequestsCount} đơn đang chờ duyệt:**");
                if (context.CompanyRecentPendingRequests.Count > 0)
                {
                    foreach (var r in context.CompanyRecentPendingRequests)
                    {
                        sb.AppendLine($"• **{r.EmployeeName}** ({r.Department}): {r.StartDate} → {r.EndDate} ({r.TotalDays:0.#} ngày) — Lý do: *{r.Reason}*");
                    }
                }
                else
                {
                    sb.AppendLine("Không có đơn nào đang chờ xử lý.");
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

        // 7. Nhóm 7: Hỏi quy định nghỉ phép / cách tạo đơn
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

        // Mặc định: Không khớp từ khóa -> Hướng dẫn trợ lý
        var fallbackSb = new StringBuilder();
        fallbackSb.AppendLine($"Xin chào **{context.FullName}**! Tôi là Trợ lý HRM tra cứu trực tiếp dữ liệu thật từ Database.");
        fallbackSb.AppendLine("Tôi có thể hỗ trợ bạn nhanh các câu hỏi sau:");
        fallbackSb.AppendLine("• *\"Tôi còn mấy ngày nghỉ năm nay?\"*");
        fallbackSb.AppendLine("• *\"Xem lịch sử đơn xin nghỉ của tôi\"*");
        fallbackSb.AppendLine("• *\"Trong 30 ngày tới ngày nào đã kín 3/3 suất nghỉ?\"*");
        fallbackSb.AppendLine("• *\"Các ngày lễ sắp tới trong năm?\"*");
        fallbackSb.AppendLine("• *\"Quy định nghỉ phép của công ty là gì?\"*");
        if (role == UserRoles.Manager || role == UserRoles.Admin || role == UserRoles.HR)
        {
            fallbackSb.AppendLine("• *\"Hôm nay có ai đang nghỉ?\"*");
            fallbackSb.AppendLine("• *\"Có bao nhiêu đơn đang chờ duyệt?\"*");
        }

        return new ChatResponseDto
        {
            Reply = fallbackSb.ToString().TrimEnd(),
            Mode = "LOCAL_DB",
            SuggestedQuestions = GetSuggestedQuestionsForRole(role)
        };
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
            "Tôi còn mấy ngày nghỉ năm nay?",
            "30 ngày tới ngày nào đã kín 3/3?",
            "Quy định nghỉ phép là gì?"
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
}
