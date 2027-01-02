# Clinical approval: checklist

For the people of the hospital who are allowed to decide. **Every line is open. No automatic test replaces a signature here.** How to check rules and references: [CLINICAL_RULE_VALIDATION.md](CLINICAL_RULE_VALIDATION.md).

| No. | Item | Where in the program | Check | Decided by (name, registration) | Date | Result |
|---|---|---|---|---|---|---|
| 1 | Triage scale | Emergency > Triage Scale | Is it the scale the hospital uses? Names, times, order | | | open |
| 2 | Medicine reference | Pharmacy > Medicine Reference | Licence, edition, 20 samples | | | open |
| 3 | Links to own medicines | same | No important medicine without a link | | | open |
| 4 | Each alert rule | Clinical Alerts > Rules | Source, severity, test cases | | | open |
| 5 | Limits of vital signs | same | Fit for adults, children, pregnancy | | | open |
| 6 | Critical laboratory limits and escalation times | Laboratory, Result review | Agreed with the laboratory | | | open |
| 7 | Codes and units of each analyser | Laboratory Quality > Analysers | Compared with print-outs | | | open |
| 8 | Medicine round | Medication rounds | Tried on a ward with real wristbands and scanners | | | open |
| 9 | Theatre checklist, anaesthesia and recovery forms | Theatre records | Fit the hospital's own standard | | | open |
| 10 | Specialist forms | Specialist services | Per specialty | | | open |
| 11 | Release of results to patients | Setting `Portal:ShowUnsignedResults` | Only signed results are shown. Is that right for every laboratory? | | | open |
| 12 | Clinical words in Spanish, French, Arabic | Patient Charts > Languages | Read by a doctor who speaks the language | | | open |
| 13 | Help texts for clinical work | Help assistant | No medical advice, right steps | | | open |
| 14 | Paper procedure when the system is down | [Plan](../operations/DISASTER_RECOVERY_PLAN.md) | Practised | | | open |
| 15 | Blood bank | Blood Bank; setting `BloodBank:CrossMatchHours`; rules in `BloodRules` | By the transfusion lead: which groups suit which patient for each component, which components need a cross-match, 72 hours of validity, emergency release, return of a bag, antibodies other than ABO and Rh D | | | open |
| 16 | Medicine comparison | Patient Charts > Medicine Comparison; setting `Clinical:ReconciliationHours` | By a clinical pharmacist: names and substances that count as the same medicine (the salt is ignored when only one side names it), what Pause and Stop do to the hospital order, 24 hours until the reminder, words in the discharge report | | | open |
| 17 | Early warning score | Nursing > Warning Scales | By a doctor and the responsible committee: the scale the hospital has adopted and the right to use it, points and ages checked against the original, steps, times for the answer and for the next observations, who has to answer, how patients with other normal values are treated | | | open |
| 18 | Register of controlled medicines | Pharmacy > Controlled Medicines > Medicines and places; setting `Clinical:ControlledCountMinutes` | By the pharmacist in charge and the management: which medicines are controlled and their class in the law, whether this register may replace the one the law asks for and how long it is kept, who may sign as second person, when a dose without a second person is allowed, how often is counted, who settles a difference and who is told outside the hospital | | | open |
| 19 | Order sets | Patient Charts > Order Sets | By the doctors in charge of each department, with the pharmacist: the content of every set with its clinical source, who may write and approve, which lines are ticked at the start, for which medicines the dose stays open, how often a set is reviewed | | | open |
| 20 | Microbiology and resistance | Microbiology > Organisms and Antibiotics, Resistance; settings `Clinical:CultureAlertDays`, `Microbiology:SmallNumber` | By the pathologist in charge, the pharmacist and infection control: lists of organisms and antibiotics, the standard and its edition, the word used for I, which medicines belong to which antibiotic, alert rules with their source, 30 days for the warning about resistance, 30 tests as the limit for "few tests", counting of the first organism of each patient | | | open |
| 21 | Waiting list and SMS | Appointments > Waiting List; Notification Settings > SMS About Appointments | By the medical director and the person responsible for privacy: what Urgent, Soon and Routine mean and who decides, the order (urgency, passed day, wait), two days as the limit for short notice, 24 hours for an answer, what a waiting patient is told for the case that the complaint gets worse, both SMS texts, how the agreement to SMS is asked | | | open |
| 22 | Messages and access for parents and carers | Patient Portal > Patient Messages; Patient Portal > Parents and Carers | By the medical director, the person responsible for privacy and legal advice: the age at which the access of parents ends (14 is a starting value, not a rule of law), what happens for young people who cannot decide themselves and for those who decide earlier, which papers are asked for, who checks for court orders and danger in the family, 12 months for carers of adults, the subjects and who answers them, 48 hours for an answer and who looks at weekends, the text that messages are not for emergencies and the emergency number | | | open |
| 23 | Growth references | Patient Charts > Growth References | By the medical board with a paediatrician: which reference is used for the children of this hospital (the CDC charts of 2000 are from the United States; many countries use the WHO standards for the first years), the ages it covers, 24 months for the corrected age, and that the program gives no warning about crossing lines | | | open |
| 24 | Drafts of notes | Patient Charts > Drafts of Notes, rules at the end of the page | By the medical director, the person responsible for privacy and legal advice, before drafts are switched on: whether doctors may use drafts at all, for which texts (progress note, course in hospital), what doctors must be told about errors, a trial in which the drafts of real stays are compared with the records, whether patients are told, 30 days for the working text, and whether a law on medical devices or on artificial intelligence applies | | | open |
| 25 | Resuscitation and care plans | Patient Charts > Care Decisions | By the medical director, the ethics committee and legal advice: the words of the decisions and treatment goals, who may decide, one year as the longest time to the review, which signed form the law asks for, what counts when nothing is recorded, and that a decision of an earlier stay still counts until a doctor looks at it | | | open |
| 26 | Dose limits | Patient Charts > Dose Limits | By the pharmacy and the medical board: every limit with its source, the medicines that need one first, whether an alert is critical or a warning, 180 days (under 18 years: 30 days) for a weight and 90 days for a kidney value, and the laboratory test that reports the eGFR. The program brings no limits, and medicines without one are not checked | | | open |
| 27 | Diets | Nursing > Diets and Kitchen List | By the dietitian, speech therapy and the head of the kitchen: the diets, textures and drinks (names after the IDDSI levels), how the kitchen gets the list before each meal, and who checks ingredients against the allergies | | | open |

## Triage scale: what is new

The program starts with five neutral steps as an example. They are **not** an official scale. A doctor can write another scale with its source; a **second** doctor must approve it. Earlier patients keep their category, and an earlier approved scale can be used again. Until somebody approves a scale the page shows a warning.

## Signature

| Clinical lead | Date | Signature |
|---|---|---|
| | | |
