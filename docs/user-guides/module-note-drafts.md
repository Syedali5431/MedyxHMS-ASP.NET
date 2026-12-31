# Drafts of notes

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

A language model on the hospital's own computer prepares lines for a note or for the course in hospital. The doctor compares, changes and saves.

## 2. Purpose

Less typing of what is already in the record, without giving patient data to anybody outside.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Drafts of Notes | Patient Charts > Drafts of Notes | SuperAdmin, Admin, Doctor |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Asking for a draft: doctors.
- Overview: doctors see their own drafts, administrators see all.
- Switching on: administrators, after the hospital has approved it.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The button **Prepare a draft** is above the text of a note and of the course in hospital.
- Below every line is the **entry of the record** it comes from. Yellow remarks name words that are not in it.
- **In the record but not in the draft** lists what is missing; the important entries come first.
- **Drafts of Notes** shows how many lines were offered, left out and taken.

## 7. Step by step

### How do I get a draft of a note?

1. Open **Write a note** in the chart, or the discharge form of the patient, and click **Prepare a draft**. It can take a minute or two. You can go on writing.
2. Compare each line with the entry of the record shown below it. A yellow remark names words or numbers that are not in the entry.
3. Mark the lines that are right and click **Put the marked lines into the text**.
4. Read **In the record but not in the draft** and add what is missing. Change the text as you need, then save it.

Nothing is saved until you save it, and it is then your own note. A language model on the hospital's own computer writes the lines. They can be wrong or incomplete.

### Why is a line left out of a draft, or no draft offered?

A line is left out when it names a number, a medicine or an act that is not in the entry it comes from, or says the opposite. The reason is shown under the lines left out.

The button is only there for doctors, when the hospital has switched drafts on and a language model runs on its own computer. The page **Drafts of Notes** shows how drafts are used.

### How do I allow or stop drafts of notes?

1. Open **Patient Charts > Drafts of Notes**.
2. Tick or untick **Doctors may use drafts**. To switch on, enter who approved the use in the hospital.
3. Click **Save**.

The setting counts everywhere and every change is recorded. Drafts can only be switched on when a language model runs on the hospital's own computer.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Save** | Drafts of Notes | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |

## 9. Important form fields

**Drafts of Notes**

| Field | Required | Kind |
|---|---|---|
| Keep the working text (days) | Yes | number |
| Doctors may use drafts | No | tick box |
| Approved by (name, role and date) | No | text |

## 10. Example

1. A doctor writes the discharge report after a stay of six days.
2. She clicks Prepare a draft and goes on with the advice for home.
3. After half a minute there are twelve lines. One was left out because it said that a medicine was given, while the record only has the order.
4. She marks nine lines, puts them into the text, adds the allergy from the list below, shortens two sentences and saves.

## 11. Screenshots

All pictures come from the running application with invented patients.

![A draft of a note beside the entries of the record](../screenshots/draft-note.png)

*A draft of a note beside the entries of the record. Page `/ClinicalChart/Chart/{id}`, signed in as Doctor.*

![Drafts of notes and how they were used](../screenshots/draft-overview.png)

*Drafts of notes and how they were used. Page `/Drafts`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Drafts are switched off in this hospital." | Write the note yourself. An administrator can switch drafts on after approval. |
| "There is not enough in the record for a draft." | Write the note yourself. |
| "Your last draft is still being written. Wait until it is ready." | One draft at a time. Go on with other work. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does patient data leave the hospital?**

No. The model runs on the hospital's own computer, and any other address is refused.

**Who is responsible for the text?**

The doctor who saves it, as for every note.

**Can I trust the lines?**

No. The program finds many errors, not all. Compare every line.

**Can a reader see that a draft was used?**

Yes, the note and the report say so.

> **Safety:** A draft can be wrong, and it can leave out what matters. Read the record, not only the draft. A draft is no advice about treatment.

## 15. Related modules

- [Patient chart (electronic health record)](module-patient-chart.md)
- [Inpatients, beds and discharge](module-inpatients.md)
