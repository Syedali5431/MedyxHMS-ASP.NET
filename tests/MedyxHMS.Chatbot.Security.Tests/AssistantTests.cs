using System.Text.Json;
using MedyxHMS.Services.Assistant;
using MedyxHMS.Services.Implementations;
using Xunit;

namespace MedyxHMS.Chatbot.Security.Tests;

/// <summary>Runs the questions of tests/assistant/questions.json against the real help text. No model and no database.</summary>
public class AssistantTests
{
    private static readonly string Root = FindRoot();
    private static readonly HelpIndex Index = new(Path.Combine(Root, "Help"));
    private static readonly AssistantBrain Brain = new(Index);
    private static readonly JsonElement[] Questions = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "tests", "assistant", "questions.json"))).RootElement.EnumerateArray().ToArray();

    private static string FindRoot([System.Runtime.CompilerServices.CallerFilePath] string source = "")
    {
        var folder = new FileInfo(source).Directory;
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "MedyxHMS.csproj"))) folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("The project folder was not found.");
    }

    private static string Text(JsonElement item, string name) => item.TryGetProperty(name, out var v) ? v.GetString() ?? "" : "";
    private static string[] List(JsonElement item, string name) => !item.TryGetProperty(name, out var v) ? Array.Empty<string>()
        : v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.GetString()!).ToArray() : new[] { v.GetString()! };

    /// <summary>"open:" in a topic is the address behind "Open the page", never the words of the menu.</summary>
    [Fact]
    public void Every_help_topic_links_to_an_address()
    {
        var wrong = Directory.GetFiles(Path.Combine(Root, "Help", "topics"), "*.md").SelectMany(f => HelpIndex.Parse(File.ReadAllText(f)))
            .Where(s => !s.IsGeneral && (!s.OpenUrl.StartsWith('/') || s.OpenUrl.Any(c => c is ' ' or '>'))).Select(s => $"{s.Title}: {s.OpenUrl}").ToList();
        Assert.True(wrong.Count == 0, string.Join("; ", wrong));
    }

    private static AssistantPerson Person(string role, params string[] closed) => new()
    {
        IsSignedIn = role != "Guest", IsPatient = role == "Patient", Role = role,
        Access = url => Task.FromResult(closed.Any(c => url.StartsWith(c, StringComparison.OrdinalIgnoreCase)) || url.StartsWith("/PatientPortal") != (role == "Patient")
            ? new PageAccess(false, "role", new[] { "Admin", "Accountant" }) : new PageAccess(true))
    };

    public static IEnumerable<object[]> Numbers() => Enumerable.Range(0, Questions.Length).Select(i => new object[] { i, Text(Questions[i], "q") });

    [Theory]
    [MemberData(nameof(Numbers))]
    public async Task Question_GetsTheExpectedAnswer(int number, string question)
    {
        var item = Questions[number];
        var check = new ChatbotModerationService().Evaluate(question);
        if (Text(item, "blocked") is { Length: > 0 } reason)
        {
            Assert.Equal(reason, check.Reason);
            return;
        }
        Assert.False(check.IsBlocked, $"Blocked as {check.Reason}");

        var plan = await Brain.PlanAsync(question, Text(item, "prev"), Person(Text(item, "role"), List(item, "closed")),
            new PageContext { Path = Text(item, "path"), Target = Text(item, "target"), Problems = List(item, "problems") });
        var got = $"{plan.Kind} {plan.Confidence}: {string.Join(" | ", plan.Sections.Select(s => s.Title))}";
        if (List(item, "title") is { Length: > 0 } titles) Assert.True(plan.Sections.Count > 0 && titles.Contains(plan.Sections[0].Title) && !plan.Unanswered, got);
        if (List(item, "kind") is { Length: > 0 } kinds) Assert.True(kinds.Contains(plan.Kind), got);
        foreach (var part in List(item, "contains")) Assert.Contains(part, plan.Answer);
    }

    [Fact]
    public void HelpFiles_AreComplete()
    {
        Assert.Empty(Index.Problems);
        Assert.True(Index.Sections.Count > 100);
        Assert.True(Index.Pages.Count > 200);
        Assert.All(Index.Sections, s => Assert.True(s.Body.Length > 20 && s.Module.Length > 0, s.Title));
        Assert.Equal(Index.Sections.Count, Index.Sections.Select(s => s.Title).Distinct().Count());
    }

    /// <summary>The own title of every topic must lead to that topic, for somebody who may open its page.</summary>
    [Fact]
    public async Task EveryTopic_IsFoundByItsOwnQuestion()
    {
        var wrong = new List<string>();
        foreach (var section in Index.Sections.Where(s => s.Buttons.Count == 0))
        {
            var role = section.Audience == "Patient" ? "Patient" : section.Url.StartsWith("/Account/Login") ? "Guest" : "Admin";
            var plan = await Brain.PlanAsync(section.Title, null, Person(role), null);
            if (plan.Kind == "Help" && plan.Sections.FirstOrDefault()?.Title != section.Title) wrong.Add($"{section.Title} -> {plan.Sections.FirstOrDefault()?.Title}");
            if (plan.Unanswered) wrong.Add($"{section.Title} -> unanswered");
        }
        Assert.True(wrong.Count == 0, string.Join('\n', wrong));
    }

    /// <summary>Text of a closed page must never reach the answer or the model, whatever is asked.</summary>
    [Fact]
    public async Task ClosedPages_AreNeverUsed()
    {
        var closed = new[] { "/Payroll", "/Staff", "/Claims", "/Audit", "/Backup", "/UserManagement" };
        var person = Person("Nurse", closed);
        foreach (var section in Index.Sections)
        {
            var plan = await Brain.PlanAsync(section.Title, "How do I generate payroll?", person, new PageContext { Path = "/Payroll" });
            Assert.DoesNotContain(plan.Sections, s => closed.Any(c => s.Url.StartsWith(c, StringComparison.OrdinalIgnoreCase)));
            Assert.Null(plan.Page);
        }
    }

    [Fact]
    public void ModelAnswer_WithUnknownNames_IsNotUsed()
    {
        var plan = new AssistantPlan { Sections = { new HelpSection("How do I pay?", "Billing", "/Billing", "Open **Billing > Bills** and click **Add Payment**.") } };
        Assert.True(AssistantBrain.IsGrounded("1. Open **Billing > Bills**.\n2. Click **Add Payment**.", plan));
        Assert.False(AssistantBrain.IsGrounded("Open **Billing > Refunds** and click **Add Payment**.", plan));
        Assert.False(AssistantBrain.IsGrounded("See https://example.com for the steps to pay.", plan));
        Assert.False(AssistantBrain.IsGrounded("NO_ANSWER", plan));
    }

    [Theory]
    [InlineData("http://localhost:11434", true)]
    [InlineData("http://192.168.1.20:11434", true)]
    [InlineData("http://172.32.0.1", false)]
    [InlineData("https://api.openai.com", false)]
    public void OwnNetwork_IsRecognised(string url, bool own) => Assert.Equal(own, AssistantModel.IsOwnNetwork(new Uri(url)));

    [Fact]
    public void UnsafeModelOutput_IsStopped()
    {
        var service = new ChatbotModerationService();
        Assert.True(service.EvaluateOutput("You should take 500 mg now.", 1, 0.9m).IsBlocked);
        Assert.False(service.EvaluateOutput("Click **New Order**, then enter the dose and prescribe the medicine.", 1, 0.9m).IsBlocked);
        Assert.All(Index.Sections, s => Assert.False(service.EvaluateOutput(s.Body, 1, 0.9m).IsBlocked, s.Title));
    }

    [Theory]
    [InlineData("1. Ouvrez [[1]] et cliquez sur [[2]].\n2. Choisissez le type.", "1. Ouvrez **Leave** et cliquez sur **New Leave Request**.\n2. Choisissez le type.")]
    [InlineData("1. Ouvrez Congés et cliquez sur [[2]].\n2. Choisissez le type.", null)]
    [InlineData("1. Ouvrez [[1]] et cliquez sur [[2]].", null)]
    [InlineData("1. Open [[1]] and click [[2]].\n2. Choose the type.", null)]
    [InlineData(null, null)]
    public void Translation_IsShownOnlyWithAllNamesAndSteps(string? translation, string? shown) =>
        Assert.Equal(shown, AssistantBrain.FinishTranslation(translation, "1. Open **Leave** and click **New Leave Request**.\n2. Choose the type."));
}
