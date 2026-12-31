using MedyxHMS.Models;
using MedyxHMS.Services.Assistant;
using MedyxHMS.Services.Clinical;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

// Purpose: Drafts of notes. What the record does not say never reaches the text, and nothing is saved without the doctor.
public class DraftTests
{
    /// <summary>Stands for the language model: answers what the test wants and keeps what it was given.</summary>
    internal sealed class Writer : IAssistantModel
    {
        public bool IsLocal { get; set; } = true;
        public string Name { get; set; } = "test-model";
        public string? Answer { get; set; }
        public string Given { get; private set; } = "";
        public int Calls { get; private set; }
        public Task<string?> CompleteAsync(IReadOnlyList<ChatTurn> turns, string? model, double temperature, int maxTokens, CancellationToken cancellation = default, int? seconds = null)
        {
            Calls++;
            Given = string.Join("\n", turns.Select(t => t.Content));
            return Task.FromResult(Answer);
        }
        public Task<IReadOnlyList<string>?> ListAsync(CancellationToken cancellation = default) => Task.FromResult<IReadOnlyList<string>?>(null);
    }

    private static async Task<ClinicalException> Refused(Func<Task> work) => await Assert.ThrowsAnyAsync<ClinicalException>(work);

    private static readonly DraftFact[] Record =
    {
        new(1, "Woman, 67 years."), new(2, "Emergency admission on 02 Jan 2027. Diagnosis at admission: pneumonia.", true), new(3, "Allergy: penicillin, reaction rash, moderate.", true),
        new(4, "02 Jan 2027 observations: temperature 38.9 °C, pulse 112 /min, blood pressure 98/60 mmHg, oxygen saturation 89 %."),
        new(5, "02 Jan 2027 imaging, chest X-ray: Right lower lobe consolidation. No pleural effusion.", true), new(6, "02 Jan 2027 medicine ordered: levofloxacin 500 mg intravenous, once daily."),
        new(7, "03 Jan 2027 progress note: Still febrile overnight. Denies chest pain. Fracture was not seen. Continue the present plan, stop oxygen and review tomorrow."), new(8, "06 Jan 2027 laboratory, C-reactive protein: 34 mg/L, High.", true), new(9, "Too long", true, false), new(10, "04 Jan 2027 operation on the list, not entered as performed: appendicectomy.", true), new(11, "05 Jan 2027 operation performed: hernia repair.", true)
    };
    private static readonly HashSet<string> Medicines = new() { "levofloxacin", "ceftriaxone", "prednisolone", "prednisone", "penicillin" };
    private static DraftLine One(string text) => Assert.Single(DraftChecker.Check(text, Record, Medicines));

    // ── The check of a line ──
    [Theory]
    [InlineData("The patient was admitted on 02 Jan 2027 with pneumonia. [2]")]
    [InlineData("On admission, the temperature was 38.9 °C, pulse 112 /min, blood pressure 98/60 mmHg and oxygen saturation 89 %. [4]")]
    [InlineData("The chest X-ray showed right lower lobe consolidation and no pleural effusion. [5]")]
    [InlineData("Levofloxacin 500 mg intravenous once daily was ordered. [6]")]
    [InlineData("- On 03 Jan 2027 the patient was still febrile overnight and denied chest pain. [7]")]
    [InlineData("The C-reactive protein was 34 mg/L, high, on 06 Jan 2027. [8]")]
    [InlineData("The patient has an allergy to penicillin with a moderate rash. [3]")]
    [InlineData("No fracture was seen. [7]")]
    [InlineData("A hernia repair was performed on 05 Jan 2027. [11]")]
    [InlineData("The plan was to continue the present plan, stop oxygen and review tomorrow. [7]")]
    public void WhatTheRecordSays_IsOffered(string text) => Assert.Equal(("", ""), (One(text).LeftOut, One(text).Look));

    [Theory]
    [InlineData("The temperature was 39.8 °C. [4]", "number 39.8")]
    [InlineData("Blood pressure was 112/60 mmHg. [4]", "number 112/60")]
    [InlineData("The patient was admitted on 03 Jan 2027 with pneumonia. [2]", "number 03")]
    [InlineData("The patient was febrile for two nights. [7]", "number 2")]
    [InlineData("Ceftriaxone was ordered. [6]", "ceftriaxone")]
    [InlineData("Levofloxacin 500 mg was given once daily. [6]", "given")]
    [InlineData("The patient improved. [8]", "improved")]
    [InlineData("The chest X-ray showed left lower lobe consolidation. [5]", "left")]
    [InlineData("The fever was due to pneumonia. [2]", "due")]
    [InlineData("The patient should be seen again. [2]", "should")]
    [InlineData("The chest X-ray showed pleural effusion. [5]", "denies")]
    [InlineData("The patient had chest pain. [7]", "denies")]
    [InlineData("A fracture was seen. [7]", "denies")]
    [InlineData("There was no consolidation. [5]", "does not deny")]
    [InlineData("There was no allergy. [3]", "does not deny")]
    [InlineData("The present plan was continued. [7]", "continued")]
    [InlineData("Oxygen was stopped. [7]", "stopped")]
    [InlineData("The patient was reviewed the following day. [7]", "following")]
    [InlineData("The patient was reviewed. [7]", "reviewed")]
    [InlineData("An appendicectomy was performed on 04 Jan 2027. [10]", "denies")]
    [InlineData("The patient underwent an appendicectomy. [10]", "underwent")]
    [InlineData("The patient was admitted on 02 Feb 2027 with pneumonia. [2]", "month feb")]
    [InlineData("No fracture was seen, indicating healthy bones. [7]", "indicating")]
    [InlineData("The patient had pneumonia.", "No entry")]
    [InlineData("The patient had pneumonia. [22]", "No entry")]
    [InlineData("The patient had pneumonia. [2][22]", "No entry")]
    [InlineData("Too long. [9]", "No entry")]
    public void WhatTheRecordDoesNotSay_IsLeftOut(string text, string why) => Assert.Contains(why, One(text).LeftOut);

    [Fact]
    public void UnknownWords_AndNumbersAtTheWrongPlace_AreMarkedForTheDoctor()
    {
        Assert.Contains("breathless", One("The patient was breathless. [7]").Look);
        // Pulse and saturation changed places: both numbers are in the entry.
        Assert.Contains("89", One("The pulse was 89 /min. [4]").Look);
        Assert.Equal("", One("The pulse was 89 /min. [4]").LeftOut);
    }

    [Fact]
    public void EverySentence_IsComparedByItself()
    {
        var lines = DraftChecker.Check("The patient denied chest pain. The present plan was continued. No fracture was seen. [7]", Record, Medicines);
        Assert.Equal(new[] { true, false, true }, lines.Select(l => l.LeftOut == ""));
        Assert.All(lines, l => Assert.Equal(new[] { 7 }, l.Facts));
        Assert.Equal("The patient was seen by Dr. Miller at 3.5 hours. [7]".Replace(" [7]", ""), Assert.Single(DraftChecker.Check("The patient was seen by Dr. Miller at 3.5 hours. [7]", Record, Medicines)).Text);
    }

    [Theory]
    [InlineData("denied", "denies", true)]
    [InlineData("stopped", "stop", true)]
    [InlineData("prednisone", "prednisolone", false)]
    [InlineData("hypertension", "hypotension", false)]
    [InlineData("febrile", "afebrile", false)]
    [InlineData("normal", "abnormal", false)]
    [InlineData("cefalexin", "cefazolin", false)]
    public void WordForms_AreTheSame_SimilarNamesAreNot(string a, string b, bool same) => Assert.Equal((same, same), (DraftChecker.SameWord(a, b), DraftChecker.SameWord(b, a)));

    [Fact]
    public void WhatIsMissing_IsNamed_ImportantFirst()
    {
        var lines = DraftChecker.Check("The patient was admitted on 02 Jan 2027. [2]\nThe patient was admitted on 02 Jan 2027. [2]\nNo allergy. [3]", Record, Medicines);
        Assert.Equal(2, lines.Count); // the same line twice counts once
        var missing = DraftChecker.NotMentioned(Record, lines);
        Assert.Equal(new[] { 3, 5, 8, 9, 10, 11, 1, 4, 6, 7 }, missing.Select(m => m.Number));
    }

    // ── What the model is given ──
    private static World Stay(string role = "Doctor", bool on = true)
    {
        var w = new World(role);
        var p = w.Db.Patients.Single();
        (p.FirstName, p.LastName, p.Phone, p.Gender, p.DateOfBirth) = ("Marlena", "Oakwood", "0400123456", "Female", DateTime.Today.AddYears(-60).AddDays(-3));
        w.Db.Settings.Add(new Setting { Key = "Drafts:Enabled", Value = on ? "true" : "false", Description = "", Category = "", Type = "" });
        w.Db.IPDAdmissions.Add(new IPDAdmission { Id = 5, PatientId = 1, DoctorId = 1, AdmissionDate = DateTime.Today.AddDays(-4), AdmissionType = "Emergency", Diagnosis = "pneumonia", Status = "Admitted" });
        w.Db.ClinicalNotes.Add(new ClinicalNote { PatientId = 1, NoteType = "Progress note", Title = "Round", Body = "Mrs Oakwood walks on the ward. MARLENA was seen by Dr Henry Miller. Call 0400123456. Denies chest pain.", WrittenAt = DateTime.Now.AddDays(-1), AuthorRole = "Doctor" });
        w.Db.ClinicalNotes.Add(new ClinicalNote { PatientId = 1, NoteType = "Progress note", Title = "Old", Body = "A note from an earlier stay.", WrittenAt = DateTime.Now.AddDays(-90) });
        w.Db.ClinicalNotes.Add(new ClinicalNote { PatientId = 1, NoteType = "Progress note", Title = "Replaced", Body = "Replaced wording.", WrittenAt = DateTime.Now.AddDays(-1), IsCurrent = false });
        w.Db.VitalSigns.Add(new VitalSign { PatientId = 1, Pulse = 199, RecordedAt = DateTime.Now.AddDays(-1), IsStruckOut = true });
        w.Db.VitalSigns.Add(new VitalSign { PatientId = 1, Pulse = 88, RecordedAt = DateTime.Now.AddDays(-1) });
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = "Testamycin", Severity = "Severe", Status = "Active" });
        w.Db.SaveChanges();
        return w;
    }

    private static async Task<int> Written(World w, string? answer, string kind = NoteDraft.Discharge)
    {
        w.Writer.Answer = answer;
        var id = await w.Drafts.StartAsync(kind, 1, EncounterTypes.Chart, kind == NoteDraft.Discharge ? 5 : null);
        while (w.Queue.TryTake(out var job)) await w.Drafts.WriteAsync(job!);
        return id;
    }

    [Fact]
    public async Task TheModel_GetsTheStay_WithoutNamesAndWithoutStruckOutEntries()
    {
        var w = Stay();
        await Written(w, null);
        var given = w.Writer.Given;
        foreach (var there in new[] { "Woman, 60 years.", "Diagnosis at admission: pneumonia", "Allergy: Testamycin, severe", "walks on the ward", "pulse 88 /min", "Dr [name]" }) Assert.Contains(there, given);
        foreach (var secret in new[] { "Marlena", "MARLENA", "Oakwood", "0400123456", "P-TEST-1", "Miller", "Henry", "199", "earlier stay", "Replaced" }) Assert.DoesNotContain(secret, given);
    }

    [Fact]
    public async Task TooMuch_IsKeptFromTheModel_ButNamedToTheDoctor()
    {
        var w = Stay();
        for (var i = 0; i < 40; i++) w.Db.ClinicalNotes.Add(new ClinicalNote { PatientId = 1, NoteType = "Nursing progress note", Title = "Shift " + i, Body = string.Join(" ", Enumerable.Repeat("quiet night", 45)) + ".", WrittenAt = DateTime.Now.AddDays(-2).AddMinutes(i), AuthorRole = "Nurse" });
        await w.Db.SaveChangesAsync();
        var facts = await w.Drafts.FactsAsync(NoteDraft.Discharge, 1, EncounterTypes.Ipd, 5);
        Assert.InRange(facts.Where(f => f.Sent).Sum(f => f.Text.Length), 5000, DraftService.MostCharacters);
        Assert.All(facts.Where(f => f.Important), f => Assert.True(f.Sent));
        Assert.Contains(facts, f => !f.Sent);
        Assert.Contains(DraftChecker.NotMentioned(facts, Array.Empty<DraftLine>()), f => !f.Sent);
    }

    [Fact]
    public void LongNotes_AreCutAtSentences_AndNothingIsLost()
    {
        var text = string.Join(" ", Enumerable.Range(1, 120).Select(i => $"Sentence number {i} ends here."));
        var parts = DraftService.Parts(text).ToList();
        Assert.True(parts.Count > 3);
        Assert.All(parts, p => Assert.True(p.Length <= 600 && p.EndsWith('.')));
        Assert.Equal(text, string.Join(" ", parts));
        Assert.Equal(1500, DraftService.Parts(new string('x', 1500)).Sum(p => p.Length));
    }

    // ── Who, when and where ──
    [Fact]
    public async Task OnlyADoctor_WithTheSwitchOn_AndALocalModel()
    {
        Assert.Contains("Only a doctor", (await Refused(() => Stay("Nurse").Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5))).Message);
        var off = Stay(on: false);
        Assert.Contains("switched off", (await Refused(() => off.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5))).Message);
        Assert.False(await off.Drafts.OfferedAsync());
        var outside = Stay();
        outside.Writer.IsLocal = false;
        Assert.Contains("not sent anywhere", (await Refused(() => outside.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5))).Message);
        Assert.False(await outside.Drafts.OfferedAsync());
        Assert.Equal((0, 0), (off.Db.NoteDrafts.Count(), outside.Writer.Calls));
        Assert.True(await Stay().Drafts.OfferedAsync());
        Assert.False(await Stay("Nurse").Drafts.OfferedAsync());
    }

    [Fact]
    public async Task ASetUpChangedWhileWaiting_StopsTheDraft()
    {
        var w = Stay();
        w.Writer.Answer = "The patient was admitted with pneumonia. [2]";
        var id = await w.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5);
        w.Writer.IsLocal = false;
        Assert.True(w.Queue.TryTake(out var job));
        await w.Drafts.WriteAsync(job!);
        Assert.Equal((0, NoteDraft.Failed), (w.Writer.Calls, (await w.Drafts.OpenAsync(id)).Draft.Status));
    }

    [Fact]
    public async Task AnUnknownStay_AnEmptyRecord_AndAConfidentialChart_AreRefused()
    {
        Assert.Contains("admission was not found", (await Refused(() => Stay().Drafts.StartAsync(NoteDraft.Discharge, 1, null, 99))).Message);
        var empty = new World("Doctor");
        empty.Db.Settings.Add(new Setting { Key = "Drafts:Enabled", Value = "true", Description = "", Category = "", Type = "" });
        empty.Db.SaveChanges();
        Assert.Contains("not enough", (await Refused(() => empty.Drafts.StartAsync(NoteDraft.Progress, 1, EncounterTypes.Chart, null))).Message);
        var closed = Stay();
        closed.Db.PatientRestrictions.Add(new PatientRestriction { PatientId = 1, Reason = "Synthetic", SetBy = "somebody", IsActive = true });
        closed.Db.SaveChanges();
        await Assert.ThrowsAsync<ChartRestrictedException>(() => closed.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5));
    }

    [Fact]
    public async Task TheSameRequestTwice_IsOneDraft_AndAnotherOneWaits()
    {
        var w = Stay();
        var id = await w.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5);
        Assert.Equal(id, await w.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5));
        Assert.Contains("still being written", (await Refused(() => w.Drafts.StartAsync(NoteDraft.Progress, 1, EncounterTypes.Chart, null))).Message);
        // Never finished: after ten minutes it says so and a new one may be asked for.
        w.Db.NoteDrafts.Single().RequestedAt = DateTime.Now.AddMinutes(-11);
        w.Db.SaveChanges();
        Assert.Equal(NoteDraft.Failed, (await w.Drafts.OpenAsync(id)).Draft.Status);
        Assert.NotEqual(id, await w.Drafts.StartAsync(NoteDraft.Progress, 1, EncounterTypes.Chart, null));
    }

    [Fact]
    public async Task AfterARestart_TheUnfinishedDraftDoesNotBlockTheNextOne()
    {
        var w = Stay();
        var id = await w.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5);
        w.Queue = new DraftQueue { Started = DateTime.Now.AddMilliseconds(1) };
        w.Act("Doctor");
        await Task.Delay(20);
        Assert.NotEqual(id, await w.Drafts.StartAsync(NoteDraft.Discharge, 1, null, 5));
        Assert.Equal(NoteDraft.Failed, (await w.Drafts.OpenAsync(id)).Draft.Status);
    }

    [Fact]
    public async Task OnlyAnAdministratorSwitchesOn_AndNamesWhoApproved()
    {
        var w = new ClinicalSafetyTests.World("Doctor");
        await Refused(() => w.Drafts.SaveRulesAsync(true, "Medical director", 30));
        w.Act("Admin");
        await Refused(() => w.Drafts.SaveRulesAsync(true, " ", 30));
        await Refused(() => w.Drafts.SaveRulesAsync(true, "Medical director", 0));
        Assert.False(await w.Drafts.SwitchedOnAsync());
        await w.Drafts.SaveRulesAsync(true, "Medical director", 14);
        Assert.True(await w.Drafts.SwitchedOnAsync());
        Assert.Equal(("Medical director", 14), (await w.Drafts.ApprovedByAsync(), await w.Drafts.KeepDaysAsync()));
        await w.Drafts.SaveRulesAsync(false, null, 14);
        Assert.False(await w.Drafts.SwitchedOnAsync());
        Assert.Equal("Medical director", await w.Drafts.ApprovedByAsync());
        w.Writer.IsLocal = false;
        await Refused(() => w.Drafts.SaveRulesAsync(true, "Medical director", 14));
    }

    // ── Taking over and saving ──
    private const string Good = "The patient was admitted with pneumonia. [2]\nThe patient was cured. [2]\nThe patient walks on the ward and denies chest pain. [4]";

    [Fact]
    public async Task ADraft_ChangesNothingInTheRecord_UntilTheDoctorSaves()
    {
        var w = Stay();
        var notes = w.Db.ClinicalNotes.Count();
        var id = await Written(w, Good, NoteDraft.Progress);
        var view = await w.Drafts.OpenAsync(id);
        Assert.Equal((NoteDraft.Ready, 1), (view.Draft.Status, view.Draft.LinesLeftOut));
        Assert.Contains("cured", view.Lines[1].LeftOut);
        Assert.Contains("Mark the lines", (await Refused(() => w.Drafts.TakeAsync(id, null))).Message);
        Assert.Contains("cannot be taken", (await Refused(() => w.Drafts.TakeAsync(id, new[] { 0, 1 }))).Message);
        Assert.Contains("cannot be taken", (await Refused(() => w.Drafts.TakeAsync(id, new[] { 7 }))).Message);
        var text = await w.Drafts.TakeAsync(id, new[] { 0 });
        Assert.Equal("The patient was admitted with pneumonia.", text);
        Assert.Equal(notes, w.Db.ClinicalNotes.Count());

        var note = await w.Chart.AddNoteAsync(1, EncounterTypes.Chart, null, "Progress note", "Round", text);
        await w.Drafts.SavedAsync(id, 1, nameof(ClinicalNote), note, text);
        var draft = w.Db.NoteDrafts.Single();
        Assert.Equal((note, 1, false), (draft.SavedId, draft.LinesTaken, draft.WasChanged));
        Assert.Contains(note, await w.Act("Doctor").Drafts.MarkedNotesAsync(1));
        // A second text cannot claim the same draft.
        await w.Drafts.SavedAsync(id, 1, nameof(ClinicalNote), 999, text);
        Assert.Equal(note, w.Db.NoteDrafts.Single().SavedId);
    }

    [Theory]
    [InlineData("The patient was admitted with pneumonia. Seen with the family.", true)]
    [InlineData("The patient was admitted with severe pneumonia.", true)]
    [InlineData("  The patient was admitted\nwith pneumonia. ", false)]
    public async Task WhatTheDoctorChanged_IsKnown(string saved, bool changed)
    {
        var w = Stay();
        var id = await Written(w, Good, NoteDraft.Progress);
        await w.Drafts.TakeAsync(id, new[] { 0 });
        await w.Drafts.SavedAsync(id, 1, nameof(ClinicalNote), 77, saved);
        Assert.Equal(changed, w.Db.NoteDrafts.Single().WasChanged);
    }

    [Fact]
    public async Task ADraft_BelongsToItsDoctor()
    {
        var w = Stay();
        var id = await Written(w, Good, NoteDraft.Progress);
        w.Act("Doctor", "doctor2");
        await Refused(() => w.Drafts.OpenAsync(id));
        await Refused(() => w.Drafts.TakeAsync(id, new[] { 0 }));
        w.Act("Doctor");
        await w.Drafts.SavedAsync(id, 1, nameof(ClinicalNote), 5, "x"); // nothing was taken over
        await w.Drafts.TakeAsync(id, new[] { 0 });
        await w.Drafts.SavedAsync(id, 2, nameof(ClinicalNote), 5, "x"); // another patient
        await w.Drafts.SavedAsync(id, 1, nameof(DischargeSummary), 5, "x"); // another kind of text
        Assert.Null(w.Db.NoteDrafts.Single().SavedId);
    }

    [Theory]
    [InlineData(null, "did not answer")]
    [InlineData("I am sorry, I cannot help.", "nothing that agrees")]
    public async Task WithoutAUsableAnswer_ThePageSaysSo(string? answer, string problem)
    {
        var w = Stay();
        var view = await w.Drafts.OpenAsync(await Written(w, answer));
        Assert.Equal(NoteDraft.Failed, view.Draft.Status);
        Assert.Contains(problem, view.Draft.Problem);
    }

    [Fact]
    public async Task TheWorkingText_GoesAfterThirtyDays_TheEvidenceStays()
    {
        var w = Stay();
        var id = await Written(w, Good, NoteDraft.Progress);
        await w.Drafts.TakeAsync(id, new[] { 0 });
        await DraftService.ClearOldAsync(w.Db, DateTime.Now.AddDays(29));
        Assert.NotEqual("", w.Db.NoteDrafts.Single().FactsJson);
        await DraftService.ClearOldAsync(w.Db, DateTime.Now.AddDays(31));
        var d = w.Db.NoteDrafts.Single();
        Assert.Equal(("", "", 2, 1), (d.FactsJson, d.LinesJson, d.LinesOffered, d.LinesTaken));
        Assert.Contains("no longer", (await Refused(() => w.Drafts.TakeAsync(id, new[] { 0 }))).Message);
    }

    [Fact]
    public void TheQueue_HasAnEnd()
    {
        var q = new DraftQueue();
        for (var i = 0; i < DraftQueue.Places; i++) Assert.True(q.TryAdd(new DraftJob(i, "", new())));
        Assert.False(q.TryAdd(new DraftJob(99, "", new())));
    }
}
