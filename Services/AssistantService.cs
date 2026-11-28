using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ApiDemo.DTOs.Assistant;
using ApiDemo.Models;

namespace ApiDemo.Services;

public class AssistantService : IAssistantService
{
    private readonly IAssistantContextService _contextService;
    private readonly ILocalAssistantFallbackService _fallbackService;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AssistantService> _logger;

    public AssistantService(
        IAssistantContextService contextService,
        ILocalAssistantFallbackService fallbackService,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<AssistantService> logger)
    {
        _contextService = contextService;
        _fallbackService = fallbackService;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<ChatResponseDto> ChatAsync(ChatRequestDto request, ClaimsPrincipal userPrincipal)
    {
        try
        {
            // 1. Thu thập dữ liệu thật theo phân quyền
            var context = await _contextService.GetContextForUserAsync(userPrincipal, request.Year);

            // 2. Chạy Local Parser trước để nhận diện ý định xin nghỉ hoặc tạo đơn
            var localRef = await _fallbackService.GenerateResponseAsync(request.Message, context);

            // Nếu có ý định tạo đơn hoặc phiếu nháp hợp lệ, trả về kết quả xác thực 100% từ Database
            if (localRef.DraftLeaveRequest != null)
            {
                return localRef;
            }

            var apiKey = _configuration["AiAssistant:ApiKey"]?.Trim();
            var model = _configuration["AiAssistant:Model"]?.Trim();
            if (string.IsNullOrWhiteSpace(model)) model = "gemini-2.5-flash";

            var timeoutSec = _configuration.GetValue<int?>("AiAssistant:TimeoutSeconds") ?? 10;
            if (timeoutSec <= 0) timeoutSec = 10;

            // Nếu không có ApiKey cấu hình -> Chạy ngay chế độ dự phòng nội bộ
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return localRef;
            }

            // Nếu có ApiKey -> Gọi Gemini API
            try
            {
                var geminiReply = await CallGeminiApiAsync(request, context, apiKey, model, timeoutSec);
                if (!string.IsNullOrWhiteSpace(geminiReply))
                {
                    return new ChatResponseDto
                    {
                        Reply = geminiReply.Trim(),
                        Mode = "AI",
                        SuggestedQuestions = localRef.SuggestedQuestions,
                        ActionLink = localRef.ActionLink,
                        DraftLeaveRequest = localRef.DraftLeaveRequest
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gọi Gemini API thất bại hoặc quá thời gian ({Timeout}s). Tự động kích hoạt cơ chế Local Fallback.", timeoutSec);
            }

            // Tự động chuyển đổi về Local Fallback nếu có lỗi xảy ra
            return localRef;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi bất ngờ trong quá trình xử lý ChatAsync. Kích hoạt phản hồi an toàn tuyệt đối.");
            return new ChatResponseDto
            {
                Reply = "Mình là Trợ lý HRM chuyên hỗ trợ tra cứu quỹ phép, lịch nghỉ và tạo đơn xin nghỉ phép. Bạn có thể chọn nhanh các gợi ý bên dưới nhé!",
                Mode = "LOCAL_DB",
                SuggestedQuestions = new List<string>
                {
                    "Tôi còn mấy ngày nghỉ năm nay?",
                    "Xem lịch sử đơn của tôi",
                    "30 ngày tới ngày nào đã kín 3/3?"
                }
            };
        }
    }

    private async Task<string?> CallGeminiApiAsync(
        ChatRequestDto request,
        AssistantDataContext context,
        string apiKey,
        string model,
        int timeoutSeconds)
    {
        using var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);

        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var contextJson = JsonSerializer.Serialize(context, new JsonSerializerOptions
        {
            WriteIndented = false,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        var systemPrompt =
            "Bạn là Trợ lý HRM chuyên nghiệp, thân thiện của hệ thống Quản lý Ngày nghỉ nội bộ công ty.\n" +
            "QUY TẮC BẮT BUỘC:\n" +
            "1. CHỈ được trả lời dựa trên thông tin trong gói dữ liệu JSON thật bên dưới. Tuyệt đối KHÔNG bịa đặt số liệu hay phỏng đoán.\n" +
            "2. Tuyệt đối tuân thủ phân quyền: người dùng có quyền Role gì thì chỉ biết các thông tin có trong JSON của họ. Nếu người dùng hỏi dữ liệu của người khác mà không có trong JSON, từ chối lịch sự.\n" +
            "3. RÀNG BUỘC PHẠM VI: Bạn CHỈ trả lời các vấn đề liên quan đến Quản lý Ngày nghỉ, Quỹ phép 12 ngày, Lịch sử duyệt đơn và Quy chế công ty. Nếu người dùng hỏi các câu hỏi ngoài lề (như ăn uống, thời tiết, giải toán, viết thơ, giải trí...), hãy từ chối lịch sự rằng bạn là Trợ lý HRM chuyên trách quản lý ngày nghỉ nên chỉ hỗ trợ công việc này.\n" +
            "4. Trả lời ngắn gọn, chuẩn xác, định dạng danh sách/xuống dòng đẹp mắt bằng tiếng Việt.\n\n" +
            $"[DỮ LIỆU THỰC TẾ TỪ DATABASE]:\n{contextJson}";

        var contents = new List<object>();

        // Thêm lịch sử hội thoại gần nhất nếu có (tối đa 4 tin gần nhất)
        if (request.History != null && request.History.Count > 0)
        {
            foreach (var turn in request.History.TakeLast(4))
            {
                contents.Add(new
                {
                    role = turn.Sender == "assistant" ? "model" : "user",
                    parts = new[] { new { text = turn.Message } }
                });
            }
        }

        contents.Add(new
        {
            role = "user",
            parts = new[]
            {
                new { text = $"{systemPrompt}\n\n[CÂU HỎI CỦA NGƯỜI DÙNG]: {request.Message}" }
            }
        });

        var payload = new { contents };
        var jsonContent = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var response = await client.PostAsync(endpoint, jsonContent);
        if (!response.IsSuccessStatusCode)
        {
            var errContent = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Gemini API trả về mã lỗi {StatusCode}: {Error}", response.StatusCode, errContent);
            return null;
        }

        var responseJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(responseJson);

        var root = doc.RootElement;
        if (root.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
        {
            var firstCandidate = candidates[0];
            if (firstCandidate.TryGetProperty("content", out var content) &&
                content.TryGetProperty("parts", out var parts) &&
                parts.GetArrayLength() > 0)
            {
                return parts[0].GetProperty("text").GetString();
            }
        }

        return null;
    }
}
