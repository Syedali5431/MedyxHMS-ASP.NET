using MedyxHMS.Services.Localization;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Translations of the interface: complete, safe and never applied to data.</summary>
public class LanguageTests
{
    private static readonly string File = Path.Combine(AppContext.BaseDirectory, "Resources", "Languages", "strings.txt");
    public LanguageTests() { InterfaceTexts.Load(File); }

    [Fact]
    public void Every_text_exists_in_every_language_with_the_same_placeholders()
    {
        Assert.True(InterfaceTexts.All.Count > 350);
        foreach (var t in InterfaceTexts.All)
        {
            Assert.Equal(3, t.Translations.Count);
            foreach (var other in t.Translations.Values)
                for (var i = 0; i < 3; i++) Assert.Equal(t.English.Contains("{" + i + "}"), other.Contains("{" + i + "}"));
        }
    }

    [Fact]
    public void Clinical_words_stay_English_until_they_are_approved()
    {
        InterfaceTexts.SetApproved(Array.Empty<string>());
        Assert.Contains("<td>Allergies</td>", PageTranslator.Translate("<td>Allergies</td>", "es"));
        InterfaceTexts.SetApproved(new[] { "es" });
        Assert.Contains("<td>Alergias</td>", PageTranslator.Translate("<td>Allergies</td>", "es"));
        Assert.Contains("<td>Allergies</td>", PageTranslator.Translate("<td>Allergies</td>", "fr"));
        InterfaceTexts.SetApproved(Array.Empty<string>());
    }

    [Fact]
    public void A_changed_clinical_word_changes_the_fingerprint()
    {
        var before = InterfaceTexts.ClinicalFingerprint("es");
        var temp = Path.GetTempFileName();
        System.IO.File.WriteAllText(temp, System.IO.File.ReadAllText(File).Replace("|Alergias|", "|Alergia|"));
        InterfaceTexts.Load(temp);
        Assert.NotEqual(before, InterfaceTexts.ClinicalFingerprint("es"));
        InterfaceTexts.Load(File);
        System.IO.File.Delete(temp);
        Assert.Equal(before, InterfaceTexts.ClinicalFingerprint("es"));
    }

    [Theory]
    [InlineData("<a href=\"/x\"><i class=\"fas\"></i> Save</a>", "<a href=\"/x\"><i class=\"fas\"></i> Guardar</a>")]
    [InlineData("<label>First name *</label>", "<label>Nombre *</label>")]
    [InlineData("<span>Email is required</span>", "<span>Correo electrónico: campo obligatorio</span>")]
    [InlineData("<span>Notes cannot exceed 500 characters</span>", "<span>Notas: máximo 500 caracteres</span>")]
    [InlineData("<span>Anna is required</span>", "<span>Anna is required</span>")]
    [InlineData("<option>Active</option>", "<option value=\"Active\">Activo</option>")]
    [InlineData("<option value=\"1\">Active</option>", "<option value=\"1\">Activo</option>")]
    [InlineData("<b>Reports &amp; Audit</b>", "<b>Informes y auditoría</b>")]
    [InlineData("<td>Save the children, Anna</td>", "<td>Save the children, Anna</td>")]
    [InlineData("<script>var a = '<b>Save</b>';</script>", "<script>var a = '<b>Save</b>';</script>")]
    [InlineData("<textarea>Save</textarea>", "<textarea>Save</textarea>")]
    [InlineData("<input value=\"Save\" title=\"Save\" />", "<input value=\"Save\" title=\"Guardar\" />")]
    [InlineData("<span translate=\"no\">Save</span>", "<span translate=\"no\">Save</span>")]
    [InlineData("<td>&lt;script&gt;alert(1)&lt;/script&gt;</td>", "<td>&lt;script&gt;alert(1)&lt;/script&gt;</td>")]
    [InlineData("<title>Patients - MedyxHMS</title>", "<title>Pacientes - MedyxHMS</title>")]
    public void Only_whole_texts_of_the_interface_are_replaced(string page, string expected) => Assert.Equal(expected, PageTranslator.Translate(page, "es"));

    [Fact]
    public void Arabic_pages_run_from_right_to_left_and_English_pages_are_unchanged()
    {
        const string page = "<html lang=\"en\"><head><link href=\"/lib/bootstrap-5.3.3/css/bootstrap.min.css?v=1\" /></head><body><p>Save</p></body></html>";
        var arabic = PageTranslator.Translate(page, "ar");
        Assert.Contains("<html lang=\"ar\" dir=\"rtl\">", arabic);
        Assert.Contains("bootstrap.rtl.min.css", arabic);
        Assert.Contains("right-to-left.css", arabic);
        Assert.Contains("حفظ", arabic);
        Assert.Same(page, PageTranslator.Translate(page, "en"));
    }

    [Fact]
    public void A_very_large_page_is_translated_quickly()
    {
        var page = "<table>" + string.Concat(Enumerable.Repeat("<tr><td class=\"a\" title='x > y'>Some name</td><td>Pending</td><td>5 < 6</td></tr>", 20000)) + "</table>";
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Contains("Pendiente", PageTranslator.Translate(page, "es"));
        Assert.True(watch.Elapsed.TotalSeconds < 3, watch.Elapsed.ToString());
    }

    // MaxLength lost its message once, and every form with such a field answered with an error page.
    [Fact]
    public void Every_rule_of_every_field_has_a_message()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddLogging();
        services.AddMvcCore(o => o.ModelMetadataDetailsProviders.Add(new TranslatableMessages())).AddDataAnnotations();
        using var provider = services.BuildServiceProvider();
        var models = provider.GetRequiredService<Microsoft.AspNetCore.Mvc.ModelBinding.IModelMetadataProvider>();
        var count = 0;
        foreach (var type in typeof(TranslatableMessages).Assembly.GetExportedTypes().Where(t => t.IsClass && !t.IsGenericTypeDefinition && t.Namespace?.StartsWith("MedyxHMS") == true))
            foreach (var property in models.GetMetadataForProperties(type))
                foreach (var rule in property.ValidatorMetadata.OfType<System.ComponentModel.DataAnnotations.ValidationAttribute>())
                {
                    Assert.False(string.IsNullOrWhiteSpace(rule.FormatErrorMessage("Name")), $"{type.Name}.{property.PropertyName}: {rule.GetType().Name}");
                    count++;
                }
        Assert.True(count > 400, count.ToString());
    }
}
