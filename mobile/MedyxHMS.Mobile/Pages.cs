using System.Text.Json;
using System.Text.Json.Nodes;
using MedyxHMS.Mobile.Core;

namespace MedyxHMS.Mobile;

/// <summary>Colours and small building blocks of all screens.</summary>
public static class Look
{
    public static readonly Color Dark = Color.FromArgb("#1a5276"), Soft = Color.FromArgb("#eef3f7"), Text = Color.FromArgb("#1f2d3a"), Quiet = Color.FromArgb("#52606d"), Alert = Color.FromArgb("#a12622");

    public static Label Say(string text, double size = 15, Color? color = null, bool bold = false) => new() { Text = text, FontSize = size, TextColor = color ?? Text, FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None, LineBreakMode = LineBreakMode.WordWrap };
    public static Button Press(string text, Func<Task> work, bool main = true)
    {
        var button = new Button { Text = text, BackgroundColor = main ? Dark : Colors.White, TextColor = main ? Colors.White : Dark, BorderColor = Dark, BorderWidth = main ? 0 : 1, CornerRadius = 8, MinimumHeightRequest = 48, FontSize = 16 };
        button.Clicked += async (_, _) => { button.IsEnabled = false; try { await work(); } finally { button.IsEnabled = true; } };
        return button;
    }
    public static Border Card(View content, Func<Task>? tap = null)
    {
        var card = new Border { Content = content, BackgroundColor = Colors.White, Stroke = Color.FromArgb("#cfd9e2"), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 }, Padding = 14, MinimumHeightRequest = 48 };
        if (tap != null) { var g = new TapGestureRecognizer(); g.Tapped += async (_, _) => await tap(); card.GestureRecognizers.Add(g); }
        return card;
    }
    public static Entry Field(string name, bool secret = false, Keyboard? keyboard = null)
    {
        var entry = new Entry { Placeholder = name, IsPassword = secret, Keyboard = keyboard ?? Keyboard.Default, IsSpellCheckEnabled = false, IsTextPredictionEnabled = false, TextColor = Text, PlaceholderColor = Quiet, BackgroundColor = Colors.White, MinimumHeightRequest = 48 };
        SemanticProperties.SetDescription(entry, name);
        return entry;
    }
}

/// <summary>A screen that loads something and shows problems as text instead of failing.</summary>
public abstract class MedyxPage : ContentPage
{
    protected readonly MedyxClient Client;
    protected readonly VerticalStackLayout Body = new() { Spacing = 12, Padding = 16 };
    private readonly ActivityIndicator _busy = new() { Color = Look.Dark, IsVisible = false, HeightRequest = 40, WidthRequest = 40, VerticalOptions = LayoutOptions.Start, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 6) };
    protected readonly Label Problem = Look.Say("", 15, Look.Alert);

    protected MedyxPage(MedyxClient client, string title)
    {
        Client = client;
        Title = title;
        BackgroundColor = Look.Soft;
        Problem.IsVisible = false;
        Problem.Padding = new Thickness(16, 12, 16, 0);
        var refresh = new RefreshView { Content = new ScrollView { Content = new VerticalStackLayout { Children = { Problem, Body } } } };
        refresh.Refreshing += async (_, _) => { await ReloadAsync(); refresh.IsRefreshing = false; };
        Content = new Grid { Children = { refresh, _busy } };
    }

    protected override async void OnAppearing() { base.OnAppearing(); await ReloadAsync(); }
    protected virtual Task LoadAsync() => Task.CompletedTask;
    protected Task ReloadAsync() => TryAsync(LoadAsync);

    protected async Task<bool> TryAsync(Func<Task> work)
    {
        _busy.IsVisible = _busy.IsRunning = true;
        Problem.IsVisible = false;
        try { await work(); return true; }
        catch (MedyxException e) { Problem.Text = e.Message; Problem.IsVisible = true; SemanticScreenReader.Announce(e.Message); return false; }
        finally { _busy.IsVisible = _busy.IsRunning = false; }
    }
}

public sealed class SignInPage : MedyxPage
{
    private readonly Entry _server = Look.Field("Address of the hospital", keyboard: Keyboard.Url), _user = Look.Field("User name or e-mail", keyboard: Keyboard.Email), _password = Look.Field("Password", secret: true), _code = Look.Field("Code from your authenticator app");
    /// <param name="notice">Why the person sees this page although they were signed in.</param>
    public SignInPage(MedyxClient client, string? notice = null) : base(client, "MedyxHMS")
    {
        _code.IsVisible = false;
        if (notice != null) Body.Add(Look.Say(notice, 15, Look.Alert));
        _password.Completed += async (_, _) => await SignInAsync();
        foreach (var v in new View[] { Look.Say("Sign in", 24, bold: true), _server, _user, _password, _code, Look.Press("Sign in", SignInAsync), Look.Say("Use the account of the website. Your data stays at the hospital; this phone keeps only a key for this device.", 13, Look.Quiet) }) Body.Add(v);
    }

    protected override async Task LoadAsync()
    {
        await Client.ResumeAsync();
        if (string.IsNullOrEmpty(_server.Text)) _server.Text = Client.Server ?? "";
    }

    private async Task SignInAsync()
    {
        var ok = await TryAsync(async () =>
        {
            try { await Client.SignInAsync(_server.Text, _user.Text, _password.Text, _code.Text, $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model}", DeviceInfo.Current.Platform.ToString()); }
            catch (MedyxException e) when (e.Code is "code_needed" or "code_wrong") { _code.IsVisible = true; _code.Text = ""; _code.Focus(); throw; }
        });
        if (!ok) return;
        _password.Text = _code.Text = "";
        App.Show(new HomePage(Client));
    }
}

public sealed class HomePage(MedyxClient client) : MedyxPage(client, "MedyxHMS")
{
    protected override async Task LoadAsync()
    {
        var me = await Client.GetAsync("me");
        var staff = me.Yes("isStaff");
        var home = await Client.GetAsync(staff ? "staff/home" : "patient/home");
        Body.Clear();
        Body.Add(Look.Say(me.Text("name"), 22, bold: true));
        var hospital = me.List("hospitals").FirstOrDefault(h => h.Text("id") == me.Text("hospitalId"));
        if (hospital.ValueKind == JsonValueKind.Object) Body.Add(Look.Say(hospital.Text("name"), 14, Look.Quiet));
        if (staff)
        {
            Body.Add(Look.Card(Look.Say($"{home.Text("appointmentsToday")} appointments today\n{home.Text("patients")} patients in your care\n{home.Text("tasks")} open tasks, {home.Text("overdue")} overdue\n{home.Text("messages")} new messages", 16)));
            if (home.Child("nextShift") is { } shift) Body.Add(Look.Card(Look.Say($"Next shift: {shift.Date("date", "ddd d MMM")}, {shift.Text("name")} {shift.Text("department")}")));
            Go("Appointments today", () => new LinesPage(Client, "Appointments today", "staff/appointments", Lines.DayAppointment, OpenPatient));
            Go("My tasks", () => new LinesPage(Client, "My tasks", "staff/tasks", Lines.Task, FinishTask));
            Go("My patients", () => new LinesPage(Client, "My patients", "staff/assignments", Lines.Stay, OpenPatient));
            Go("Find a patient", () => new LinesPage(Client, "Find a patient", "staff/patients", Lines.Patient, OpenPatient, "Name, number or phone"));
            Go("Shifts", () => new LinesPage(Client, "Shifts", "staff/shifts", Lines.Shift));
            Go("Messages", () => new LinesPage(Client, "Messages", "staff/messages", Lines.Message, (p, l) => p.Navigation.PushAsync(new MessagePage(Client, l.Id)), add: ("Write a message", () => new WritePage(Client, null, "", null))));
        }
        if (me.Yes("isPatient"))
        {
            if (!staff)
            {
                var next = home.Child("next");
                Body.Add(Look.Card(Look.Say(next is { } n ? $"Next appointment\n{Lines.Appointment(n).Title}\n{Lines.Appointment(n).Detail}" : "No appointment is planned.", 16)));
                if (home.Number("openBills") > 0) Body.Add(Look.Card(Look.Say($"{home.Text("openBills")} open bills: {home.Number("openAmount"):N2}", 16)));
            }
            Go("Appointments", () => new LinesPage(Client, "Appointments", "patient/appointments", Lines.Appointment, CancelAppointment, add: ("Ask for an appointment", () => new BookPage(Client))));
            Go("Test results", () => new LinesPage(Client, "Test results", "patient/results", Lines.Result));
            Go("Prescriptions", () => new LinesPage(Client, "Prescriptions", "patient/prescriptions", Lines.Prescription));
            Go("Medical records", () => new LinesPage(Client, "Medical records", "patient/records", Lines.Record));
            Go("Bills", () => new LinesPage(Client, "Bills", "patient/bills", Lines.Bill));
            Go("Payments", () => new LinesPage(Client, "Payments", "patient/payments", Lines.Payment));
            Go("My details", () => new ProfilePage(Client));
        }
        Go(me.Number("unread") > 0 ? $"Notices ({me.Text("unread")} new)" : "Notices", () => new LinesPage(Client, "Notices", "notifications", Lines.Notice, async (p, l) => { await Client.PostAsync($"notifications/{l.Id}/read"); }));
        Go("My devices", () => new LinesPage(Client, "My devices", "devices", Lines.Device, SignOutDevice));
        if (me.List("hospitals").Count() > 1) Body.Add(Look.Press("Change hospital", () => ChangeHospital(me), main: false));
        Body.Add(Look.Press("Sign out", async () => { await Client.SignOutAsync(); App.Show(new SignInPage(Client)); }, main: false));
    }

    private void Go(string text, Func<Page> page) => Body.Add(Look.Press(text, () => Navigation.PushAsync(page())));
    private Task OpenPatient(LinesPage page, Line line) => page.Navigation.PushAsync(new PatientPage(Client, line.Id));

    private async Task ChangeHospital(JsonElement me)
    {
        var all = me.List("hospitals").ToList();
        var choice = await DisplayActionSheetAsync("Hospital", "Cancel", null, all.Select(h => h.Text("name")).ToArray());
        if (all.FirstOrDefault(h => h.Text("name") == choice) is { ValueKind: JsonValueKind.Object } h && await TryAsync(() => Client.PostAsync("hospital", new JsonObject { ["hospitalId"] = (int)h.Number("id") }))) await ReloadAsync();
    }

    private async Task FinishTask(LinesPage page, Line line)
    {
        var choice = await page.DisplayActionSheetAsync(line.Title, "Cancel", null, "Done", "Not done, with a reason", "Open the patient");
        if (choice == "Open the patient") { await page.Navigation.PushAsync(new PatientPage(Client, line.Data.Text("patientId"))); return; }
        if (choice is not ("Done" or "Not done, with a reason")) return;
        var note = await page.DisplayPromptAsync(line.Title, choice == "Done" ? "Note (may stay empty)" : "Why was it not done?", maxLength: 1000);
        if (note == null) return;
        await Client.PostAsync($"staff/tasks/{line.Id}/finish", new JsonObject { ["done"] = choice == "Done", ["outcome"] = note });
    }

    private async Task CancelAppointment(LinesPage page, Line line)
    {
        if (!line.Data.Yes("canCancel") || !await page.DisplayAlertAsync("Cancel this appointment?", line.Title + "\n" + line.Detail, "Cancel the appointment", "Keep it")) return;
        await Client.PostAsync($"patient/appointments/{line.Id}/cancel", new JsonObject { ["reason"] = "Cancelled in the app" });
    }

    private async Task SignOutDevice(LinesPage page, Line line)
    {
        if (line.Data.Yes("isThis") || !await page.DisplayAlertAsync("Sign out this device?", line.Title, "Sign out", "Cancel")) return;
        await Client.PostAsync($"devices/{line.Id}/sign-out");
    }
}

/// <summary>A list of records. Tapping a line can do something; the list is loaded again afterwards.</summary>
public sealed class LinesPage : MedyxPage
{
    private readonly string _path;
    private readonly Func<JsonElement, Line> _line;
    private readonly Func<LinesPage, Line, Task>? _tap;
    private readonly Entry? _search;
    private readonly VerticalStackLayout _list = new() { Spacing = 10 };

    public LinesPage(MedyxClient client, string title, string path, Func<JsonElement, Line> line, Func<LinesPage, Line, Task>? tap = null, string? search = null, (string Text, Func<Page> Page)? add = null) : base(client, title)
    {
        (_path, _line, _tap) = (path, line, tap);
        if (add is { } a) Body.Add(Look.Press(a.Text, () => Navigation.PushAsync(a.Page())));
        if (search != null)
        {
            _search = Look.Field(search);
            _search.Completed += async (_, _) => await ReloadAsync();
            Body.Add(_search);
            Body.Add(Look.Press("Search", ReloadAsync));
        }
        Body.Add(_list);
    }

    protected override async Task LoadAsync()
    {
        if (_search != null && (_search.Text?.Trim().Length ?? 0) < 2) { _list.Clear(); _list.Add(Look.Say("Enter at least two letters.", color: Look.Quiet)); return; }
        var data = await Client.GetAsync(_path + (_search == null ? "" : "?q=" + Uri.EscapeDataString(_search.Text!.Trim())));
        _list.Clear();
        foreach (var line in data.List().Select(_line)) _list.Add(Draw(line));
        if (_list.Count == 0) _list.Add(Look.Say("Nothing here.", color: Look.Quiet));
    }

    private Border Draw(Line line)
    {
        var box = new VerticalStackLayout { Spacing = 4, Children = { Look.Say(line.Title, 16, bold: true) } };
        if (line.Badge.Length > 0) box.Add(Look.Say(line.Badge, 13, line.Warn ? Look.Alert : Look.Dark, bold: true));
        if (line.Detail.Length > 0) box.Add(Look.Say(line.Detail, 14, Look.Quiet));
        var card = Look.Card(box, _tap == null ? null : async () => { if (await TryAsync(() => _tap(this, line))) await ReloadAsync(); });
        SemanticProperties.SetDescription(card, $"{line.Title}. {line.Badge}. {line.Detail}");
        return card;
    }
}

public sealed class PatientPage(MedyxClient client, string id) : MedyxPage(client, "Patient")
{
    protected override async Task LoadAsync()
    {
        var parts = Lines.Bedside(await Client.GetAsync("staff/patients/" + id));
        Body.Clear();
        foreach (var (title, text) in parts) Body.Add(Look.Card(new VerticalStackLayout { Spacing = 4, Children = { Look.Say(title, 16, title == "Allergies" ? Look.Alert : null, true), Look.Say(text) } }));
        Body.Add(Look.Say("The whole chart is on the website.", 13, Look.Quiet));
    }
}

public sealed class ProfilePage(MedyxClient client) : MedyxPage(client, "My details")
{
    protected override async Task LoadAsync()
    {
        var p = await Client.GetAsync("patient/profile");
        Body.Clear();
        foreach (var (label, text) in new[] { ("Name", p.Text("name")), ("Patient number", p.Text("number")), ("Date of birth", p.Date("born")), ("Gender", p.Text("gender")), ("Blood group", p.Text("bloodGroup")), ("Phone", p.Text("phone")), ("E-mail", p.Text("email")), ("Address", p.Text("address")) })
            if (text.Length > 0) Body.Add(Look.Card(new VerticalStackLayout { Children = { Look.Say(label, 13, Look.Quiet), Look.Say(text, 16) } }));
        Body.Add(Look.Say("Something is wrong? Change it on the website or ask the hospital.", 13, Look.Quiet));
    }
}

public sealed class BookPage : MedyxPage
{
    private readonly Picker _doctor = new() { Title = "Doctor", TextColor = Look.Text, TitleColor = Look.Quiet }, _hospital = new() { Title = "Hospital", TextColor = Look.Text, TitleColor = Look.Quiet };
    private readonly DatePicker _date = new() { MinimumDate = DateTime.Today, MaximumDate = DateTime.Today.AddYears(1), Date = DateTime.Today.AddDays(1), TextColor = Look.Text };
    private readonly TimePicker _time = new() { Time = new TimeSpan(9, 0, 0), Format = "HH:mm", TextColor = Look.Text };
    private readonly Editor _reason = new() { Placeholder = "Reason of the visit", MaxLength = 500, HeightRequest = 110, TextColor = Look.Text, PlaceholderColor = Look.Quiet, BackgroundColor = Colors.White };
    private List<JsonElement> _doctors = new(), _hospitals = new();

    public BookPage(MedyxClient client) : base(client, "Ask for an appointment")
    {
        foreach (var v in new View[] { _hospital, _doctor, _date, _time, _reason, Look.Press("Send the request", SendAsync), Look.Say("The hospital confirms the appointment.", 13, Look.Quiet) }) Body.Add(v);
        SemanticProperties.SetDescription(_date, "Date");
        SemanticProperties.SetDescription(_time, "Time");
        SemanticProperties.SetDescription(_reason, "Reason of the visit");
    }

    protected override async Task LoadAsync()
    {
        if (_doctors.Count > 0) return;
        var choice = await Client.GetAsync("patient/booking");
        _doctors = choice.List("doctors").ToList();
        _hospitals = choice.List("hospitals").ToList();
        _doctor.ItemsSource = _doctors.Select(d => $"{d.Text("name")} ({d.Text("specialty")})").ToList();
        _hospital.ItemsSource = _hospitals.Select(h => h.Text("name")).ToList();
        _hospital.SelectedIndex = _hospitals.Count == 1 ? 0 : -1;
        _hospital.IsVisible = _hospitals.Count > 1;
    }

    private async Task SendAsync()
    {
        var ok = await TryAsync(async () =>
        {
            if (_doctor.SelectedIndex < 0 || _hospital.SelectedIndex < 0) throw new MedyxException("invalid", "Choose a hospital and a doctor.");
            var when = (_date.Date ?? DateTime.Today).Date + (_time.Time ?? TimeSpan.Zero);
            await Client.PostAsync("patient/appointments", new JsonObject { ["doctorId"] = (int)_doctors[_doctor.SelectedIndex].Number("id"), ["hospitalId"] = (int)_hospitals[_hospital.SelectedIndex].Number("id"), ["when"] = when.ToString("yyyy-MM-dd'T'HH:mm:ss"), ["reason"] = _reason.Text });
        });
        if (!ok) return;
        await DisplayAlertAsync("Request sent", "The hospital will confirm your appointment.", "OK");
        await Navigation.PopAsync();
    }
}

public sealed class MessagePage(MedyxClient client, string id) : MedyxPage(client, "Message")
{
    protected override async Task LoadAsync()
    {
        var m = await Client.GetAsync("staff/messages/" + id);
        Body.Clear();
        Body.Add(Look.Say(m.Text("subject"), 20, bold: true));
        Body.Add(Look.Say($"{m.Text("from")}, {m.Date("at", "d MMM yyyy HH:mm")}", 13, Look.Quiet));
        Body.Add(Look.Card(Look.Say(m.Text("body"))));
        var subject = m.Text("subject");
        if (m.Yes("canReply")) Body.Add(Look.Press("Answer", () => Navigation.PushAsync(new WritePage(Client, m.Text("senderId"), m.Text("from"), (id, subject.StartsWith("Re: ") ? subject : "Re: " + subject)))));
    }
}

public sealed class WritePage : MedyxPage
{
    private readonly Entry _find = Look.Field("Name of the colleague"), _subject = Look.Field("Subject");
    private readonly Editor _text = new() { Placeholder = "Message", MaxLength = 4000, HeightRequest = 180, TextColor = Look.Text, PlaceholderColor = Look.Quiet, BackgroundColor = Colors.White };
    private readonly Label _to = Look.Say("");
    private readonly VerticalStackLayout _found = new() { Spacing = 6 };
    private readonly (string Id, string Subject)? _reply;
    private string? _recipient;

    public WritePage(MedyxClient client, string? recipient, string name, (string Id, string Subject)? reply) : base(client, "Write a message")
    {
        (_recipient, _reply) = (recipient, reply);
        _to.Text = recipient == null ? "To: nobody chosen yet" : "To: " + name;
        _subject.Text = reply?.Subject ?? "";
        _subject.MaxLength = 200;
        SemanticProperties.SetDescription(_text, "Message");
        Body.Add(_to);
        if (recipient == null) { Body.Add(_find); Body.Add(Look.Press("Find", FindAsync, main: false)); Body.Add(_found); }
        Body.Add(_subject);
        Body.Add(_text);
        Body.Add(Look.Press("Send", SendAsync));
    }

    private Task FindAsync() => TryAsync(async () =>
    {
        var people = (await Client.GetAsync("staff/colleagues?q=" + Uri.EscapeDataString(_find.Text?.Trim() ?? ""))).List().ToList();
        _found.Clear();
        if (people.Count == 0) _found.Add(Look.Say("Nobody was found. Enter at least two letters.", color: Look.Quiet));
        foreach (var p in people) _found.Add(Look.Press(p.Text("name"), () => { _recipient = p.Text("id"); _to.Text = "To: " + p.Text("name"); _found.Clear(); return Task.CompletedTask; }, main: false));
    });

    private async Task SendAsync()
    {
        if (await TryAsync(() => Client.PostAsync("staff/messages", new JsonObject { ["recipientId"] = _recipient, ["subject"] = _subject.Text, ["body"] = _text.Text, ["replyTo"] = _reply is { } r ? int.Parse(r.Id) : null }))) await Navigation.PopAsync();
    }
}
