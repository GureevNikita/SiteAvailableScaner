using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

var apiUrl = args.FirstOrDefault() ?? Prompt("API URL", "http://localhost:5000");
using var http = new HttpClient { BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/") };

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    PropertyNameCaseInsensitive = true
};
json.Converters.Add(new JsonStringEnumConverter());

Guid? selectedUserId = null;
string? selectedUserName = null;

Console.WriteLine("Site Available Scanner UI");
Console.WriteLine($"API: {http.BaseAddress}");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. Create user");
    Console.WriteLine("2. List and select user");
    Console.WriteLine("3. Load user by id");
    Console.WriteLine("4. Rename selected user");
    Console.WriteLine("5. Add email to selected user");
    Console.WriteLine("6. Remove email from selected user");
    Console.WriteLine("7. Add monitor");
    Console.WriteLine("8. List monitors");
    Console.WriteLine("9. Edit monitor");
    Console.WriteLine("10. Check monitor now");
    Console.WriteLine("11. Show monitor report");
    Console.WriteLine("12. Pause/resume monitor");
    Console.WriteLine("13. Delete monitor");
    Console.WriteLine("14. Delete selected user");
    Console.WriteLine("0. Exit");
    Console.WriteLine($"Selected user: {(selectedUserId is null ? "none" : $"{selectedUserName} ({selectedUserId})")}");

    switch (Prompt("Choose").Trim())
    {
        case "1": await CreateUser(); break;
        case "2": await SelectUser(); break;
        case "3": await LoadUser(); break;
        case "4": await RenameUser(); break;
        case "5": await AddEmail(); break;
        case "6": await RemoveEmail(); break;
        case "7": await AddMonitor(); break;
        case "8": await ListMonitors(); break;
        case "9": await EditMonitor(); break;
        case "10": await CheckMonitor(); break;
        case "11": await ShowReport(); break;
        case "12": await TogglePause(); break;
        case "13": await DeleteMonitor(); break;
        case "14": await DeleteUser(); break;
        case "0": return;
        default: Console.WriteLine("Unknown command."); break;
    }
}

async Task CreateUser()
{
    var name = PromptRequired("User name");
    var email = PromptRequired("Recipient email");
    var response = await Send<UserResponse>(HttpMethod.Post, "api/users/", new
    {
        name,
        emails = new[] { email }
    });

    if (response is not null)
    {
        selectedUserId = response.Id;
        selectedUserName = response.Username;
        PrintJson(response);
    }
}

async Task SelectUser()
{
    var users = await Send<List<UserResponse>>(HttpMethod.Get, "api/users/");
    if (users is null || users.Count == 0)
    {
        Console.WriteLine("No users found.");
        return;
    }

    for (var i = 0; i < users.Count; i++)
        Console.WriteLine($"{i + 1}. {users[i].Username} | {string.Join(", ", users[i].Emails)} | {users[i].Id}");

    var index = ReadInt("User number", 1) - 1;
    if (index < 0 || index >= users.Count)
    {
        Console.WriteLine("Invalid user number.");
        return;
    }

    selectedUserId = users[index].Id;
    selectedUserName = users[index].Username;
    PrintJson(users[index]);
}

async Task LoadUser()
{
    if (!Guid.TryParse(PromptRequired("User id"), out var id))
    {
        Console.WriteLine("Invalid GUID.");
        return;
    }

    var response = await Send<UserResponse>(HttpMethod.Get, $"api/users/{id}");
    if (response is not null)
    {
        selectedUserId = response.Id;
        selectedUserName = response.Username;
        PrintJson(response);
    }
}

async Task RenameUser()
{
    if (!RequireUser()) return;
    var name = PromptRequired("New user name");
    var response = await Send<JsonElement?>(HttpMethod.Put,
        $"api/users/{selectedUserId}/name",
        new { name });
    if (response is not null)
    {
        selectedUserName = name;
        Console.WriteLine("User name updated.");
    }
}

async Task AddEmail()
{
    if (!RequireUser()) return;
    var response = await Send<JsonElement?>(HttpMethod.Post,
        $"api/users/{selectedUserId}/emails",
        new { email = PromptRequired("Email") });
    if (response is not null) Console.WriteLine("Email added.");
}

async Task RemoveEmail()
{
    if (!RequireUser()) return;
    var email = PromptRequired("Email to remove");
    var response = await Send<JsonElement?>(HttpMethod.Delete,
        $"api/users/{selectedUserId}/emails/{Uri.EscapeDataString(email)}");
    if (response is not null) Console.WriteLine("Email removed.");
}

async Task AddMonitor()
{
    if (!RequireUser()) return;

    var response = await Send<MonitorResponse>(HttpMethod.Post,
        $"api/users/{selectedUserId}/monitors/", new
        {
            name = PromptRequired("Monitor name"),
            url = PromptRequired("URL (for example https://example.com)"),
            checkIntervalSeconds = ReadInt("Check interval seconds", 60),
            timeoutSeconds = ReadInt("Timeout seconds", 10),
            slowResponseThresholdMs = ReadInt("Slow response threshold (ms)", 1000),
            expectedStatusCodes = ReadStatusCodes(),
            notifyOn = ReadNotifyTransitions()
        });

    if (response is not null) PrintJson(response);
}

async Task EditMonitor()
{
    if (!RequireUser()) return;
    var id = ReadGuid("Monitor id");
    if (id is null) return;

    var current = await Send<MonitorResponse>(HttpMethod.Get,
        $"api/users/{selectedUserId}/monitors/{id}");
    if (current is null) return;

    var response = await Send<MonitorResponse>(HttpMethod.Put,
        $"api/users/{selectedUserId}/monitors/{id}", new
        {
            name = Prompt("Monitor name", current.Name),
            url = Prompt("URL", current.Url),
            checkIntervalSeconds = ReadInt("Check interval seconds", (int)current.CheckIntervalSeconds),
            timeoutSeconds = ReadInt("Timeout seconds", (int)current.TimeoutSeconds),
            slowResponseThresholdMs = ReadInt("Slow response threshold (ms)", (int)current.SlowResponseThresholdMs),
            expectedStatusCodes = ReadStatusCodes(current.ExpectedStatusCodes),
            notifyOn = ReadNotifyTransitions()
        });
    if (response is not null) PrintJson(response);
}

int[] ReadStatusCodes(int[]? current = null)
{
    var fallback = current is { Length: > 0 } ? string.Join(",", current) : "200";
    var input = Prompt("Expected HTTP status codes", fallback);
    var values = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(x => int.TryParse(x, out _))
        .Select(int.Parse)
        .Where(x => x is >= 100 and <= 599)
        .Distinct()
        .ToArray();
    return values.Length == 0 ? new[] { 200 } : values;
}

async Task ListMonitors()
{
    if (!RequireUser()) return;
    var response = await Send<List<MonitorResponse>>(HttpMethod.Get, $"api/users/{selectedUserId}/monitors/");
    if (response is not null) PrintJson(response);
}

async Task CheckMonitor()
{
    if (!RequireUser()) return;
    var id = ReadGuid("Monitor id");
    if (id is null) return;

    var response = await Send<CheckResultResponse>(HttpMethod.Post,
        $"api/users/{selectedUserId}/monitors/{id}/check");
    if (response is not null) PrintJson(response);
}

async Task ShowReport()
{
    if (!RequireUser()) return;
    var id = ReadGuid("Monitor id");
    if (id is null) return;

    var from = DateTimeOffset.UtcNow.AddDays(-1).ToString("O");
    var to = DateTimeOffset.UtcNow.ToString("O");
    var response = await Send<JsonElement?>(HttpMethod.Get,
        $"api/users/{selectedUserId}/monitors/{id}/report?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}");
    if (response is not null) PrintJson(response);
}

async Task TogglePause()
{
    if (!RequireUser()) return;
    var id = ReadGuid("Monitor id");
    if (id is null) return;

    var current = await Send<MonitorResponse>(HttpMethod.Get,
        $"api/users/{selectedUserId}/monitors/{id}");
    if (current is null) return;

    var action = current.IsPaused ? "resume" : "pause";
    var response = await Send<JsonElement?>(HttpMethod.Post,
        $"api/users/{selectedUserId}/monitors/{id}/{action}");
    if (response is not null) Console.WriteLine($"Monitor {action}d.");
}

async Task DeleteUser()
{
    if (!RequireUser()) return;
    Console.WriteLine($"This will delete user '{selectedUserName}' and all their monitors.");
    if (Prompt("Type DELETE to confirm") != "DELETE") return;

    var response = await Send<JsonElement?>(HttpMethod.Delete,
        $"api/users/{selectedUserId}");
    if (response is not null)
    {
        selectedUserId = null;
        selectedUserName = null;
        Console.WriteLine("User deleted.");
    }
}

async Task DeleteMonitor()
{
    if (!RequireUser()) return;
    var id = ReadGuid("Monitor id");
    if (id is null) return;
    if (Prompt("Type DELETE to confirm") != "DELETE") return;

    await Send<JsonElement?>(HttpMethod.Delete,
        $"api/users/{selectedUserId}/monitors/{id}");
}

async Task<T?> Send<T>(HttpMethod method, string path, object? body = null)
{
    try
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: json);

        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            if (!string.IsNullOrWhiteSpace(text)) Console.WriteLine(text);
            return default;
        }

        if (string.IsNullOrWhiteSpace(text))
            return default;
        return JsonSerializer.Deserialize<T>(text, json);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
    {
        Console.WriteLine($"Request failed: {ex.Message}");
        return default;
    }
}

bool RequireUser()
{
    if (selectedUserId is not null) return true;
    Console.WriteLine("Create or load a user first.");
    return false;
}

Guid? ReadGuid(string label)
{
    return Guid.TryParse(PromptRequired(label), out var id) ? id : InvalidGuid();

    static Guid? InvalidGuid()
    {
        Console.WriteLine("Invalid GUID.");
        return null;
    }
}

int ReadInt(string label, int fallback)
{
    var value = Prompt(label, fallback.ToString());
    return int.TryParse(value, out var result) && result > 0 ? result : fallback;
}

string PromptRequired(string label)
{
    while (true)
    {
        var value = Prompt(label);
        if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
        Console.WriteLine("Value is required.");
    }
}

string Prompt(string label, string? defaultValue = null)
{
    Console.Write($"{label}{(defaultValue is null ? "" : $" [{defaultValue}]")}: ");
    var value = Console.ReadLine();
    return string.IsNullOrWhiteSpace(value) ? defaultValue ?? "" : value;
}

object[]? ReadNotifyTransitions()
{
    Console.WriteLine("Notification transitions:");
    Console.WriteLine("  1. Available -> Unavailable");
    Console.WriteLine("  2. Unavailable -> Available");
    Console.WriteLine("  3. Available -> Slowed");
    Console.WriteLine("  4. Slowed -> Available");
    Console.WriteLine("  5. Unavailable -> Slowed");
    Console.WriteLine("  6. Slowed -> Unavailable");
    Console.WriteLine("  Enter = all transitions");

    var input = Prompt("Choose numbers separated by comma");
    if (string.IsNullOrWhiteSpace(input)) return null;

    var transitions = new (string From, string To)[]
    {
        ("Available", "Unavailable"),
        ("Unavailable", "Available"),
        ("Available", "Slowed"),
        ("Slowed", "Available"),
        ("Unavailable", "Slowed"),
        ("Slowed", "Unavailable")
    };

    var result = new List<object>();
    foreach (var token in input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        if (int.TryParse(token, out var number) && number >= 1 && number <= transitions.Length)
        {
            var transition = transitions[number - 1];
            result.Add(new { from = transition.From, to = transition.To });
        }
    }

    return result.Count == 0 ? null : result.ToArray();
}

void PrintJson<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, json));

public sealed record UserResponse(Guid Id, string Username, string[] Emails);
public sealed record MonitorResponse(
    Guid Id,
    string Name,
    string Url,
    double CheckIntervalSeconds,
    double TimeoutSeconds,
    double SlowResponseThresholdMs,
    int[] ExpectedStatusCodes,
    bool IsPaused,
    string? LastStatus,
    DateTimeOffset? LastCheckedAt);
public sealed record CheckResultResponse(Guid Id, string Status, DateTimeOffset CheckedAt, double ResponseTimeMs, string? FailureReason);
