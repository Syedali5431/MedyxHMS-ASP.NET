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

    public static IEnumerable<(string Question, string Title, string Role)> Read() => Read("paraphrases.txt");

    /// <summary>"Title|kind|question"; a follow-up is written "question before >> question".</summary>
    public static IEnumerable<(string Title, string Role, string Kind, string? Before, string Question)> ReadFresh(string file)
    {
        var role = "Admin";
        foreach (var line in File.ReadAllLines(Path.Combine(Root(), "tests", "assistant", file)).Where(l => l.Trim().Length > 0))
        {
            if (line.StartsWith('#')) { role = line[1..].Trim(); continue; }
            var parts = line.Split('|', 3);
            var talk = parts[2].Split(" >> ");
            yield return (parts[0].Trim(), role, parts[1].Trim(), talk.Length > 1 ? talk[0].Trim() : null, talk[^1].Trim());
        }
    }

    private static IEnumerable<(string Question, string Title, string Role)> Read(string file)
    {
        var role = "Admin";
        foreach (var line in File.ReadAllLines(Path.Combine(Root(), "tests", "assistant", file)).Where(l => l.Trim().Length > 0))
        {
            if (line.StartsWith('#')) { role = line[1..].Trim(); continue; }
            var parts = line.Split('|');
            foreach (var question in parts.Skip(1)) yield return (question.Trim(), parts[0].Trim(), role);
        }
    }

    public static AssistantPerson Person(string role) => new()
    {
        IsSignedIn = true, IsPatient = role == "Patient", Role = role == "Patient" ? "Patient" : "Admin",
        Access = url => Task.FromResult(new PageAccess(url == "/MyDevices" || url.StartsWith("/PatientPortal") == (role == "Patient")))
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
        // 24 December 2026: 128 right before everyday words were added to the topics, 153 after, 199 with Help/examples.txt (10 wrong). New help text must not make it worse.
        Assert.True(right >= 195 && wrong <= 10, $"right {right}, wrong {wrong}");
        Assert.Equal(0, invented);
    }

    [Fact]
    public void TheRightTopic_IsNearlyAlwaysAmongTheCandidates()
    {
        var index = new HelpIndex(Path.Combine(Root(), "Help"));
        var ranks = new List<int>();
        foreach (var (question, title, role) in Read().Where(q => q.Role != "Unknown"))
        {
            var hits = index.Search(question, s => s.Buttons.Count == 0 && (s.IsGeneral || (s.Audience == "Patient") == (role == "Patient")), 200).Select(h => h.Section.Title).ToList();
            ranks.Add(hits.IndexOf(title) is var i and >= 0 ? i : 999);
        }
        Assert.True(ranks.Count(r => r < 12) >= 270, "The model chooses from twelve candidates.");
        _output.WriteLine("RECALL " + string.Join(" ", new[] { 1, 3, 5, 8, 12, 16, 20, 30 }.Select(n => $"@{n}={ranks.Count(r => r < n)}")) + $" of {ranks.Count}");
    }

    /// <summary>
    /// The sets that were written before the search was changed (heldout.txt) or by the model itself (generated.txt).
    /// MEDYX_SET names the file, MEDYX_LIVE_MODEL the model (empty: words only), MEDYX_STEP and MEDYX_FROM take every n-th question.
    /// </summary>
    [Fact]
    public async Task FreshQuestions_AreMeasured()
    {
        var file = Environment.GetEnvironmentVariable("MEDYX_SET");
        if (string.IsNullOrEmpty(file)) return;
        var model = Environment.GetEnvironmentVariable("MEDYX_LIVE_MODEL");
        var (step, from) = (int.Parse(Environment.GetEnvironmentVariable("MEDYX_STEP") ?? "1"), int.Parse(Environment.GetEnvironmentVariable("MEDYX_FROM") ?? "0"));
        var index = new HelpIndex(Path.Combine(Root(), "Help"));
        var brain = new AssistantBrain(index);
        var client = new AssistantModel(new Clients(), new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), Microsoft.Extensions.Logging.Abstractions.NullLogger<AssistantModel>.Instance);
        var examples = index.Sections.ToDictionary(s => s.Title, s => s.Examples.Append(s.Title).Select(e => HelpIndex.Terms(e).ToHashSet()).ToList());
        var lines = new List<string>();
        foreach (var (title, role, kind, before, question) in ReadFresh(file).Where((_, i) => i % step == from))
        {
            var plan = await brain.PlanAsync(question, before, Person(role), null);
            if (plan.Choices.Count > 0 && !string.IsNullOrEmpty(model))
                plan = AssistantBrain.Decide(plan, await client.CompleteAsync(new[] { new ChatTurn("system", AssistantBrain.ChoicePrompt(plan)), new ChatTurn("user", "Question: " + question) }, model, 0, 40));
            var first = plan.Unanswered ? null : plan.Sections.FirstOrDefault()?.Title;
            var result = role == "Unknown" ? (plan.Unanswered ? "right" : "WRONG") : first == title ? "right" : plan.Sections.Any(s => s.Title == title) ? "listed" : plan.Unanswered ? "silent" : "WRONG";
            // Nearly the same words as an example in the help: counted apart, because such a question proves little.
            var asked = HelpIndex.Terms(question).ToHashSet();
            var near = role != "Unknown" && asked.Count > 0 && examples[title].Any(e => e.Count > 0 && (double)e.Count(asked.Contains) / e.Union(asked).Count() >= 0.6) ? "near" : "fresh";
            lines.Add($"RESULT|{kind}|{result}|{near}|{question}|{first ?? "-"}|{title}");
        }
        foreach (var line in lines) _output.WriteLine(line);
        Assert.NotEmpty(lines);
    }

    /// <summary>A phrase the topic lists itself decides; the model is not asked and cannot choose something else.</summary>
    [Theory]
    [InlineData("patient fell out of bed where do i write that down", "How do I report an incident?")]
    public async Task APhraseOfTheTopic_Decides(string question, string title)
    {
        var plan = await new AssistantBrain(new HelpIndex(Path.Combine(Root(), "Help"))).PlanAsync(question, null, Person("Nurse"), null);
        Assert.Equal(title, plan.Sections.First().Title);
        Assert.Empty(plan.Choices);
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
        int before = 0, right = 0, listed = 0, silent = 0, wrong = 0, known = 0, foreign = 0, invented = 0, asked = 0, none = 0;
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
                if (AssistantBrain.FoundNone(reply)) none++;
                plan = AssistantBrain.Decide(plan, reply);
            }
            if (role == "Unknown") { foreign++; if (!plan.Unanswered) { invented++; _output.WriteLine($"INVENTED: {question} -> {plan.Sections.FirstOrDefault()?.Title}"); } continue; }
            known++;
            if (!plan.Unanswered && plan.Sections.FirstOrDefault()?.Title == title) right++;
            else if (plan.Sections.Any(s => s.Title == title)) listed++;
            else if (plan.Unanswered) silent++;
            else { wrong++; _output.WriteLine($"WRONG: {question} -> {plan.Sections.FirstOrDefault()?.Title} (expected {title})"); }
        }
        times.Sort();
        _output.WriteLine($"TOTAL {known}: words alone {before}; with {model}: right {right}, listed {listed}, silent {silent}, wrong {wrong}; foreign {foreign}, answered {invented}; model asked {asked} times, said none {none}, median {times[times.Count / 2]:0.0} s, slowest {times[^1]:0.0} s");
    }

    private sealed class Clients : IHttpClientFactory { public HttpClient CreateClient(string name) => new(); }
}
