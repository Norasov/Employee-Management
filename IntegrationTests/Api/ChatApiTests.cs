using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Application.DTOs.Chat;
using Domain.Enums;
using Domain.Models;

namespace IntegrationTests.Api;

public class ChatApiTests : IDisposable
{
    private readonly FakeAi _ai = new();
    private readonly ApiFactory _factory;

    public ChatApiTests() => _factory = new ApiFactory { AiHandler = _ai };

    public void Dispose() => _factory.Dispose();

    private static ChatRequestDTO Ask(string text) => new() { Messages = [new() { Role = "user", Content = text }] };

    private static string Answer(string text) =>
        JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = text } } } });

    private static string CallTool(string name, string arguments = "{}") => JsonSerializer.Serialize(new
    {
        choices = new[]
        {
            new
            {
                message = new
                {
                    role = "assistant",
                    tool_calls = new[]
                    {
                        new
                        {
                            id = "call-1",
                            type = "function",
                            function = new { name, arguments },
                            extra_content = new { google = new { thought_signature = "signature-1" } }
                        }
                    }
                }
            }
        }
    });

    private Task<int> AddLeaveRequestAsync() => _factory.WithDbAsync(async db =>
    {
        db.LeaveRequests.Add(new LeaveRequest
        {
            Employee = new Employee
            {
                FirstName = "Ali",
                LastName = "Valiev",
                Email = "ali@secret.com",
                Phone = "+992000111",
                Salary = 98765,
                Department = new Department { Name = "Отдел IT" },
                Position = new Position { Title = "Developer" }
            },
            LeaveType = LeaveType.Vacation,
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date.AddDays(5),
            Reason = "private-reason",
            Status = LeaveStatus.Pending
        });
        return await db.SaveChangesAsync();
    });

    private string LastToolResult() =>
        _ai.Requests[^1]["messages"]!.AsArray().Last(m => (string?)m!["role"] == "tool")!["content"]!.GetValue<string>();

    [Fact]
    public async Task Ask_Anonymous_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/chat", Ask("Привет"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_ai.Requests);
    }

    [Fact]
    public async Task Ask_Admin_SendsEmployeesWithoutPrivateFields()
    {
        await AddLeaveRequestAsync();
        _ai.Reply(CallTool("get_employees"));
        _ai.Reply(Answer("В IT работает Ali."));
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/chat", Ask("Кто работает в IT?"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("В IT работает Ali.", (await response.Content.ReadFromJsonAsync<ChatReplyDTO>())!.Reply);
        var result = LastToolResult();
        Assert.Contains("Valiev", result);
        Assert.Contains("Отдел IT", result);
        Assert.DoesNotContain("98765", result);
        Assert.DoesNotContain("ali@secret.com", result);
        Assert.DoesNotContain("+992000111", result);
        Assert.Contains("signature-1", _ai.Requests[^1].ToJsonString());
    }

    [Fact]
    public async Task Ask_Admin_SendsLeaveRequestsWithoutReason()
    {
        await AddLeaveRequestAsync();
        _ai.Reply(CallTool("get_leave_requests"));
        _ai.Reply(Answer("Одна."));
        var client = await _factory.CreateAdminClientAsync();

        await client.PostAsJsonAsync("/api/chat", Ask("Сколько заявок ждут решения?"));

        Assert.Contains("Pending", LastToolResult());
        Assert.DoesNotContain("private-reason", LastToolResult());
    }

    [Theory]
    [InlineData("get_employees")]
    [InlineData("get_leave_requests")]
    public async Task Ask_EmployeeRole_CannotReadAdminData(string tool)
    {
        await AddLeaveRequestAsync();
        _ai.Reply(CallTool(tool));
        _ai.Reply(Answer("Нет доступа."));
        var client = await _factory.CreateEmployeeClientAsync();

        await client.PostAsJsonAsync("/api/chat", Ask("Покажи сотрудников"));

        Assert.DoesNotContain(tool, _ai.Requests[0]["tools"]!.ToJsonString());
        Assert.Equal("Ошибка: инструмент недоступен.", LastToolResult());
    }

    [Fact]
    public async Task Ask_EmployeeRole_CanReadDepartments()
    {
        await AddLeaveRequestAsync();
        _ai.Reply(CallTool("get_departments", ""));
        _ai.Reply(Answer("Отдел IT."));
        var client = await _factory.CreateEmployeeClientAsync();

        await client.PostAsJsonAsync("/api/chat", Ask("Какие есть отделы?"));

        Assert.Contains("Отдел IT", LastToolResult());
    }

    [Fact]
    public async Task Ask_InvalidToolArguments_ModelGetsErrorAndCanAnswer()
    {
        _ai.Reply(CallTool("get_departments", "{oops"));
        _ai.Reply(Answer("Не получилось."));
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/chat", Ask("Какие есть отделы?"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Ошибка: неверные аргументы.", LastToolResult());
    }

    [Fact]
    public async Task Ask_ModelOnlyCallsTools_StopsWithServiceUnavailable()
    {
        for (var i = 0; i < 10; i++)
            _ai.Reply(CallTool("get_departments"));
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/chat", Ask("Какие есть отделы?"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(5, _ai.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "quota-details")]
    [InlineData(HttpStatusCode.OK, "<html>")]
    [InlineData(HttpStatusCode.OK, "{}")]
    public async Task Ask_ProviderFails_ReturnsServiceUnavailableWithoutDetails(HttpStatusCode status, string body)
    {
        _ai.Reply(body, status);
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/chat", Ask("Привет"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("quota-details", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Ask_NoApiKey_ReturnsServiceUnavailable()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/chat", Ask("Привет"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("Chat:ApiKey", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("""{"messages":[]}""")]
    [InlineData("""{"messages":[null]}""")]
    [InlineData("""{"messages":null}""")]
    [InlineData("""{"messages":[{"role":"system","content":"x"}]}""")]
    [InlineData("""{"messages":[{"role":"user","content":" "}]}""")]
    [InlineData("""{"messages":[{"role":"assistant","content":"x"}]}""")]
    public async Task Ask_InvalidMessages_ReturnsBadRequest(string json)
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsync("/api/chat", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_ai.Requests);
    }

    [Fact]
    public async Task Ask_TooLongMessage_ReturnsBadRequest()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/chat", Ask(new string('a', 4001)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Ask_LongHistory_SendsOnlyRecentMessagesStartingWithUser()
    {
        _ai.Reply(Answer("Ок"));
        var client = await _factory.CreateAdminClientAsync();
        var request = new ChatRequestDTO
        {
            Messages = [.. Enumerable.Range(0, 31).Select(i =>
                new ChatMessageDTO { Role = i % 2 == 0 ? "user" : "assistant", Content = new string('a', i == 30 ? 1 : 5000) })]
        };

        var response = await client.PostAsJsonAsync("/api/chat", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sent = _ai.Requests[0]["messages"]!.AsArray();
        Assert.Equal(20, sent.Count); // system + 19: первое из последних 20 было от assistant
        Assert.Equal("user", (string?)sent[1]!["role"]);
        Assert.Equal(4000, sent[1]!["content"]!.GetValue<string>().Length);
    }

    [Fact]
    public async Task ChatPage_IsServedAtRoot()
    {
        var response = await _factory.CreateClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    private class FakeAi : HttpMessageHandler
    {
        private readonly Queue<(HttpStatusCode Status, string Body)> _replies = new();
        public List<JsonNode> Requests { get; } = [];

        public void Reply(string body, HttpStatusCode status = HttpStatusCode.OK) => _replies.Enqueue((status, body));

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("Bearer test-key", request.Headers.Authorization?.ToString());
            Requests.Add(JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!);
            var (status, body) = _replies.Dequeue();
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
