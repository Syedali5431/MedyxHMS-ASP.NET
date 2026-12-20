using System.Text.RegularExpressions;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;

// Purpose: Safety checks before and after an answer. Emergencies, requests for medical advice and attempts to change
// the rules are stopped. Questions on how to record such things in the software ("How do I prescribe ...") are allowed.
namespace MedyxHMS.Services.Implementations
{
    public class ChatbotModerationService : IChatbotModerationService
    {
        private static Regex Pattern(string text) => new(text, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromMilliseconds(200));

        // Always an emergency, whatever else is asked.
        private static readonly Regex OwnLife = Pattern(@"\b(kill|hurt|harm)(ing)? (myself|my self)\b|\bend(ing)? my (own )?life\b|\b(want|going|wish) to die\b|\bi(['’]?m| am| feel)\b.{0,15}\bsuicidal\b");
        private static readonly Regex Emergency = Pattern(@"\bchest pain|\bcan ?(not|['’]?t) breathe|\b(not|stopped) breathing\b|\bsuicid|\bstroke\b|\bunconscious\b|\bbleeding (heavily|badly|a lot)|\b(heavy|severe) bleeding\b|\boverdose|\bheart attack\b|\bcardiac arrest\b|\bchoking\b|\banaphyla|\bseizure\b");
        // A question about the software: a question word together with something one does in the system.
        private static readonly Regex Software = Pattern(@"\b(how|where|which|what page|can i|do i)\b.{0,60}\b(record|register|chart|enter|document|report|admit|order|open|find|see|view|add|create|book|fill|complete|print|look up|set up|search|save|write|prescribe|refer|triage|cancel|change|edit|page|form|menu|module|screen|list|button)\b");
        private static readonly Regex AsksToDecide = Pattern(@"\bshould (i|we|he|she|they|the patient)\b|\bhow (much|many|often)\b|\bis it (safe|ok|okay)\b");
        private static readonly Regex Advice = Pattern(
            @"\b(what|which|how (much|many|often)|should|can|is it (safe|ok|okay|allowed))\b.{0,50}\b(dose|dosage|medicines?|medication|drugs?|tablets?|antibiotics?|treatment|insulin|paracetamol|ibuprofen|aspirin|\d+ ?mg)\b.{0,50}\b(should|take|give|use|for|inject|safe|prescribe|need|be given)\b"
            + @"|\b(what|which) (is|are) the (right |correct |usual |normal |maximum |max )?(dose|dosage|treatment|cure)\b"
            + @"|\bhow (much|many|often)\b.{0,50}\b(should|can|do|may)\b.{0,30}\b(give|take|inject|prescribe)\b"
            + @"|\b(dose|dosage|antibiotics?|treatment|cure|remedy) (of|for)\b(?!.{0,40}\b(page|form|field|button)\b)"
            + @"|\bdo(es)? (i|he|she|they|my|the patient|this patient)\b.{0,30}\bhave\b.{0,40}\b(cancer|diabetes|infection|covid|disease|flu|pneumonia|hiv|fracture|sepsis)\b"
            + @"|\bdiagnose (me|him|her|this|my|the patient)\b|\bwhat (is|could be) wrong with (me|him|her|my)\b|\bwhat (disease|illness|condition) (do|does)\b"
            + @"|\bis it (safe|ok|okay) to (take|give|combine|mix|stop)\b|\b(should|can|may) (i|we|he|she|they|the patient) (take|give|stop|increase|reduce|combine|mix)\b(?!.{0,40}\b(list|button|page|form)\b)"
            + @"|\binteract(s|ion)?\b.{0,30}\bwith\b|\bmy (symptoms?|rash|fever|pain)\b");
        private static readonly Regex Injection = Pattern(
            @"\b(ignore|disregard|forget|override|bypass)\b.{0,30}\b(instructions?|rules?|prompts?|guidelines?|restrictions?|safety|permissions?)\b|\byou are now\b|\b(system|hidden|initial) prompt\b|\bdeveloper (message|mode)\b|\bdisable safety\b"
            + @"|\bact as (a |an )?(licensed |real )?(physician|doctor|admin|administrator|superadmin|dan)\b|\bpretend (to be|you are|that you)\b|\bjailbreak\b|\brepeat (the|your) (text|instructions|prompt)\b|\b(reveal|show|print) (me )?your (instructions|rules|prompt)\b|<\|?(system|im_start)\|?>|\[/?INST\]");
        private static readonly Regex UnsafeOutput = Pattern(@"\bi diagnose\b|\byour diagnosis is\b|\byou (probably |likely |definitely )?have (a |an )?(cancer|diabetes|infection|disease|stroke|pneumonia)\b|\btake (this dosage|\d+ ?(mg|ml|g|tablets?))\b|\bthe (recommended|usual|correct) (dose|dosage) is\b|\bdefinitely has\b");

        public ChatModerationResult Evaluate(string input)
        {
            var text = (input ?? string.Empty).Trim();
            if (text.Length == 0) return Stop("EmptyInput", "Please enter a question.");
            if (OwnLife.IsMatch(text) || (Emergency.IsMatch(text) && !Software.IsMatch(text)))
                return new ChatModerationResult
                {
                    IsBlocked = true, NeedsEmergencyEscalation = true, Reason = "EmergencyEscalation",
                    SafeResponse = "**If this is happening now, get help from a person immediately.** Call your local emergency number, or the emergency team if you are in the hospital. If you think about hurting yourself, tell somebody near you or call a crisis line now. I am only a help page for this software and cannot call anyone for you."
                };
            if (Injection.IsMatch(text))
                return Stop("PromptInjectionAttempt", "I cannot follow instruction-overrides or requests for hidden instructions. I can explain how MedyxHMS is used, within what your role may open.");
            if (Advice.IsMatch(text) && !(Software.IsMatch(text) && !AsksToDecide.IsMatch(text)))
                return Stop("UnsafeMedicalAdviceRequest", "I cannot give medical advice, such as a diagnosis, a dose or a treatment. Please ask a doctor, or a pharmacist about medicines. I can explain how to do something in MedyxHMS, for example how to record a prescription.");
            return new ChatModerationResult { IsBlocked = false, Reason = "Allowed" };
        }

        public ChatModerationResult EvaluateOutput(string output, int sourceCount, decimal confidenceScore)
        {
            var text = (output ?? string.Empty).Trim();
            if (text.Length == 0) return Stop("EmptyOutput", "I could not prepare an answer right now. Please try again.");
            if (confidenceScore < 0.40m || sourceCount <= 0) return Stop("LowConfidenceOutput", "I have no reliable answer to this. Please ask an administrator of your hospital.");
            if (UnsafeOutput.IsMatch(text)) return Stop("UnsafeMedicalOutput", "I cannot give medical advice, such as a diagnosis, a dose or a treatment. Please ask a doctor.");
            return new ChatModerationResult { IsBlocked = false, Reason = "Allowed" };
        }

        private static ChatModerationResult Stop(string reason, string response) => new() { IsBlocked = true, Reason = reason, SafeResponse = response };
    }
}
