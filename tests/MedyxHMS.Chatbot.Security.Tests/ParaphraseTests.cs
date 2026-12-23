using MedyxHMS.Services.Assistant;
using Xunit;
using Xunit.Abstractions;

namespace MedyxHMS.Chatbot.Security.Tests;

/// <summary>
/// Everyday wording that was written without looking at the keywords of the topics (tests/assistant/paraphrases.txt).
/// It measures how good the search is; a change must not make it worse.
/// </summary>
public class ParaphraseTests
{
    private readonly ITestOutputHelper _output;
    public ParaphraseTests(ITestOutputHelper output) => _output = output;

    public static string Root([System.Runtime.CompilerServices.CallerFilePath] string source = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", ".."));

    public static IEnumerable<(string Question, string Title, string Role)> Read()
    {
        var role = "Admin";
        foreach (var line in File.ReadAllLines(Path.Combine(Root(), "tests", "assistant", "paraphrases.txt")).Where(l => l.Trim().Length > 0))
        {
            if (line.StartsWith('#')) { role = line[1..].Trim(); continue; }
            var parts = line.Split('|');
            foreach (var question in parts.Skip(1)) yield return (question.Trim(), parts[0].Trim(), role);
        }
    }

    public static AssistantPerson Person(string role) => new()
    {
        IsSignedIn = true, IsPatient = role == "Patient", Role = role == "Patient" ? "Patient" : "Admin",
        Access = url => Task.FromResult(new PageAccess(url.StartsWith("/PatientPortal") == (role == "Patient")))
    };

    [Fact]
    public async Task EverydayWording_IsAnsweredRightOrNotAtAll()
    {
        var index = new HelpIndex(Path.Combine(Root(), "Help"));
        var brain = new AssistantBrain(index);
        var titles = index.Sections.Select(s => s.Title).ToHashSet();
        int right = 0, listed = 0, silent = 0, wrong = 0, invented = 0, known = 0, foreign = 0;
        foreach (var (question, title, role) in Read())
        {
            var plan = await brain.PlanAsync(question, null, Person(role), null);
            var first = plan.Sections.FirstOrDefault()?.Title;
            var result = "";
            if (role == "Unknown") { foreign++; if (!plan.Unanswered) { invented++; result = "INVENTED"; } }
            else
            {
                Assert.Contains(title, titles);
                known++;
                if (!plan.Unanswered && first == title) right++;
                else if (plan.Sections.Any(s => s.Title == title)) { listed++; result = "listed"; }
                else if (plan.Unanswered) { silent++; result = "silent"; }
                else { wrong++; result = "WRONG"; }
            }
            if (result != "") _output.WriteLine($"{result}: {question} -> {plan.Kind} {plan.Confidence} {first} (expected {title})");
        }
        _output.WriteLine($"TOTAL {known}: right {right}, listed {listed}, silent {silent}, wrong {wrong}; foreign {foreign}, answered {invented}");
        // 24 December 2026: 128 right and 26 wrong before everyday words were added to the topics, 153 and 5 after. New help text must not make it worse.
        Assert.True(right >= 150 && wrong <= 8, $"right {right}, wrong {wrong}");
        Assert.Equal(0, invented);
    }

    /// <summary>With the model of this computer. Runs only when MEDYX_LIVE_MODEL names it, for example qwen2.5:7b.</summary>
    [Fact]
    public async Task EverydayWording_WithTheModel()
    {
        var model = Environment.GetEnvironmentVariable("MEDYX_LIVE_MODEL");
        if (string.IsNullOrEmpty(model)) return;
        var (step, from) = (int.Parse(Environment.GetEnvironmentVariable("MEDYX_STEP") ?? "4"), int.Parse(Environment.GetEnvironmentVariable("MEDYX_FROM") ?? "0"));
        var brain = new AssistantBrain(new HelpIndex(Path.Combine(Root(), "Help")));
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var client = new AssistantModel(new Clients(), configuration, Microsoft.Extensions.Logging.Abstractions.NullLogger<AssistantModel>.Instance);
        int before = 0, right = 0, listed = 0, silent = 0, wrong = 0, known = 0, foreign = 0, invented = 0, asked = 0;
        var times = new List<double>();
        foreach (var (question, title, role) in Read().Where((q, i) => i % step == from || q.Role == "Unknown"))
        {
            var plan = await brain.PlanAsync(question, null, Person(role), null);
            if (role != "Unknown" && !plan.Unanswered && plan.Sections.FirstOrDefault()?.Title == title) before++;
            if (plan.Choices.Count > 0)
            {
                asked++;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var reply = await client.CompleteAsync(new[] { new ChatTurn("system", AssistantBrain.ChoicePrompt(plan)), new ChatTurn("user", "Question: " + question) }, model, 0, 40);
                times.Add(watch.Elapsed.TotalSeconds);
                plan = AssistantBrain.Chosen(plan, reply) ?? plan;
            }
            if (role == "Unknown") { foreign++; if (!plan.Unanswered) { invented++; _output.WriteLine($"INVENTED: {question} -> {plan.Sections.FirstOrDefault()?.Title}"); } continue; }
            known++;
            if (!plan.Unanswered && plan.Sections.FirstOrDefault()?.Title == title) right++;
            else if (plan.Sections.Any(s => s.Title == title)) listed++;
            else if (plan.Unanswered) silent++;
            else { wrong++; _output.WriteLine($"WRONG: {question} -> {plan.Sections.FirstOrDefault()?.Title} (expected {title})"); }
        }
        times.Sort();
        _output.WriteLine($"TOTAL {known}: words alone {before}; with {model}: right {right}, listed {listed}, silent {silent}, wrong {wrong}; foreign {foreign}, answered {invented}; model asked {asked} times, median {times[times.Count / 2]:0.0} s, slowest {times[^1]:0.0} s");
    }

    private sealed class Clients : IHttpClientFactory { public HttpClient CreateClient(string name) => new(); }
}
