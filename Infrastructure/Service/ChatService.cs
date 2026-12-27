using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Application.DTOs.Chat;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Service;

// Работает с любым OpenAI-совместимым API: Gemini, Groq, Ollama. Провайдер задаётся в секции Chat.
public class ChatService(
    HttpClient httpClient,
    IOptions<ChatSettings> options,
    IDepartmentService departmentService,
    IPositionService positionService,
    IEmployeeService employeeService,
    ILeaveRequestService leaveRequestService,
    ILogger<ChatService> logger) : IChatService
{
    private const int MaxMessages = 20;
    private const int MaxMessageLength = 4000;
    private const int MaxRounds = 5;
    private const int PageSize = 100;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        // Без экранирования кириллицы ответы инструментов занимают в разы меньше токенов.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient = httpClient;
    private readonly ChatSettings _settings = options.Value;
    private readonly IDepartmentService _departmentService = departmentService;
    private readonly IPositionService _positionService = positionService;
    private readonly IEmployeeService _employeeService = employeeService;
    private readonly ILeaveRequestService _leaveRequestService = leaveRequestService;
    private readonly ILogger<ChatService> _logger = logger;

    private record ToolArguments(string? Search, int? Page);

    public async Task<ServiceStatusCodes<ChatReplyDTO>> AskAsync(
        ChatRequestDTO chatDTO, bool isAdmin, CancellationToken cancellationToken)
    {
        var history = chatDTO.Messages;

        if (history.Any(m => m?.Role is not ("user" or "assistant") || string.IsNullOrWhiteSpace(m.Content)))
            return ServiceStatusCodes<ChatReplyDTO>.BadRequest("У сообщения должна быть роль user или assistant и непустой текст.");

        if (history.LastOrDefault()?.Role != "user")
            return ServiceStatusCodes<ChatReplyDTO>.BadRequest("Последним должно быть сообщение пользователя.");

        if (history[^1].Content.Length > MaxMessageLength)
            return ServiceStatusCodes<ChatReplyDTO>.BadRequest($"Сообщение не может быть длиннее {MaxMessageLength} символов.");

        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            return ServiceStatusCodes<ChatReplyDTO>.ServiceUnavailable("Чат-бот не настроен: не задан Chat:ApiKey.");

        JsonArray messages = [Message("system", SystemPrompt(isAdmin))];
        foreach (var m in history.TakeLast(MaxMessages).SkipWhile(m => m.Role != "user"))
            messages.Add(Message(m.Role, m.Content.Length > MaxMessageLength ? m.Content[..MaxMessageLength] : m.Content));

        try
        {
            for (var round = 0; round < MaxRounds; round++)
            {
                var answer = await CompleteAsync(messages, isAdmin, cancellationToken);

                if (answer["tool_calls"] is not JsonArray { Count: > 0 } toolCalls)
                {
                    var reply = answer["content"]?.GetValue<string>();
                    if (string.IsNullOrWhiteSpace(reply))
                        break;
                    return ServiceStatusCodes<ChatReplyDTO>.Ok(new ChatReplyDTO { Reply = reply });
                }

                // Сообщение модели возвращаем без изменений: Gemini кладёт в него служебные подписи.
                messages.Add(answer.DeepClone());
                foreach (var call in toolCalls)
                {
                    messages.Add(new JsonObject
                    {
                        ["role"] = "tool",
                        ["tool_call_id"] = call!["id"]?.GetValue<string>(),
                        ["content"] = await RunToolAsync(call["function"]!, isAdmin)
                    });
                }
            }

            _logger.LogWarning("Чат-бот не дал ответа за {MaxRounds} обращений к модели", MaxRounds);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested &&
            e is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(e, "Ошибка при обращении к AI-провайдеру");
        }

        return ServiceStatusCodes<ChatReplyDTO>.ServiceUnavailable("Чат-бот сейчас недоступен, попробуйте позже.");
    }

    private async Task<JsonNode> CompleteAsync(JsonArray messages, bool isAdmin, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_settings.BaseUrl.TrimEnd('/')}/chat/completions")
        {
            Content = JsonContent.Create(new JsonObject
            {
                ["model"] = _settings.Model,
                ["messages"] = messages.DeepClone(),
                ["tools"] = Tools(isAdmin)
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"AI-провайдер вернул {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(cancellationToken)}");

        var body = await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken);
        return (body?["choices"] as JsonArray)?.FirstOrDefault()?["message"]
            ?? throw new JsonException("В ответе AI-провайдера нет choices[0].message.");
    }

    private async Task<string> RunToolAsync(JsonNode function, bool isAdmin)
    {
        var arguments = new ToolArguments(null, null);
        try
        {
            if (function["arguments"]?.GetValue<string>() is { Length: > 0 } json)
                arguments = JsonSerializer.Deserialize<ToolArguments>(json, JsonOptions) ?? arguments;
        }
        catch (JsonException)
        {
            return "Ошибка: неверные аргументы.";
        }

        var page = arguments.Page ?? 1;

        // Доступ проверяется здесь, а не только списком инструментов: модель может назвать любое имя.
        // Зарплаты, email, телефоны и причины отпусков провайдеру не отправляются.
        return (function["name"]?.GetValue<string>(), isAdmin) switch
        {
            ("get_departments", _) => ToJson(await _departmentService.GetDepartmentsAsync(
                new DepartmentFilter { Name = arguments.Search, Page = page, PageSize = PageSize }), d => d),

            ("get_positions", _) => ToJson(await _positionService.GetPositionsAsync(
                new PositionFilter { Title = arguments.Search, Page = page, PageSize = PageSize }), p => p),

            ("get_employees", true) => ToJson(await _employeeService.GetEmployeesAsync(
                new EmployeeFilter { Search = arguments.Search, Page = page, PageSize = PageSize }),
                r => new
                {
                    r.Page,
                    r.PageSize,
                    r.TotalCount,
                    Items = r.Items.Select(e => new
                    {
                        e.Id, e.FirstName, e.LastName, e.HireDate, e.IsActive, e.DepartmentName, e.PositionTitle
                    })
                }),

            // shortcut: отдаёт все заявки сразу, при тысячах заявок нужна пагинация в ILeaveRequestService
            ("get_leave_requests", true) => ToJson(await _leaveRequestService.GetLeaveRequestsAsync(null),
                r => r.Select(l => new
                {
                    l.Id, l.EmployeeId, l.EmployeeName, l.LeaveType, l.StartDate, l.EndDate, l.Status, l.CreatedAt
                })),

            _ => "Ошибка: инструмент недоступен."
        };
    }

    private static string ToJson<T>(ServiceStatusCodes<T> result, Func<T, object?> select) =>
        result.Type == StatusCodes.Ok
            ? JsonSerializer.Serialize(select(result.Data!), JsonOptions)
            : $"Ошибка: {result.Error}";

    private static JsonObject Message(string role, string content) => new() { ["role"] = role, ["content"] = content };

    private static string SystemPrompt(bool isAdmin) =>
        $"""
        Ты помощник системы учёта сотрудников. Сегодня {DateTime.UtcNow:yyyy-MM-dd}.
        Отвечай кратко, простым текстом без Markdown, на языке пользователя.
        Данные компании бери только из инструментов и никогда не выдумывай. Если TotalCount больше PageSize, запроси остальные страницы.
        Ты можешь только читать данные, изменить их ты не можешь.
        Зарплаты, email, телефоны сотрудников и причины отпусков тебе недоступны: предложи посмотреть их в API.
        {(isAdmin ? "" : "Данные о сотрудниках и заявках на отпуск доступны только администратору.")}
        """;

    private static JsonArray Tools(bool isAdmin)
    {
        JsonArray tools =
        [
            Tool("get_departments", "Список отделов", "Часть названия отдела"),
            Tool("get_positions", "Список должностей с вилкой зарплат", "Часть названия должности")
        ];
        if (isAdmin)
        {
            tools.Add(Tool("get_employees", "Список сотрудников с отделом, должностью и датой приёма. IsActive=false означает, что сотрудник уволен",
                "Часть имени или фамилии (одно слово). По отделу и должности не ищет"));
            tools.Add(Tool("get_leave_requests", "Все заявки на отпуск. Status: Pending, Approved, Rejected"));
        }
        return tools;
    }

    private static JsonObject Tool(string name, string description, string? searchDescription = null) => new()
    {
        ["type"] = "function",
        ["function"] = new JsonObject
        {
            ["name"] = name,
            ["description"] = description,
            ["parameters"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = searchDescription is null ? new JsonObject() : new JsonObject
                {
                    ["search"] = new JsonObject { ["type"] = "string", ["description"] = searchDescription },
                    ["page"] = new JsonObject { ["type"] = "integer", ["description"] = "Номер страницы, с 1" }
                }
            }
        }
    };
}
