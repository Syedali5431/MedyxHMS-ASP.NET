# Microbiology and resistance

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Culture results with material, growth, organisms and the table of antibiotics, the link to infection control and the overview of resistance.

## 2. Purpose

The ward learns early which medicine will not work, and infection control hears of organisms that need a decision.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Cultures | Microbiology > Cultures | SuperAdmin, Admin, Lab Technician, Pathologist |
| Resistance | Microbiology > Resistance | SuperAdmin, Admin, Doctor, Pharmacist, Lab Technician, Pathologist |
| Organisms and Antibiotics | Microbiology > Organisms and Antibiotics | SuperAdmin, Admin, Doctor, Pharmacist, Lab Technician, Pathologist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Entering cultures and giving out reports: laboratory technicians and pathologists.
- Signing: pathologists.
- Reading reports: also doctors, nurses, pharmacists and administrators.
- Linking antibiotics to medicines: pharmacists and pathologists.
- Approving an alert rule: a doctor or pathologist who did not write it.
- Resistance: doctors, pharmacists, laboratory and administrators.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Microbiology**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Cultures** has three lists: in work, to sign and signed.
- A **culture** holds growth, site, microscopy and comment, and below them one card for each organism.
- A **report** shows what was given out: S is sensitive, I is intermediate, R is resistant. Earlier reports stay readable.
- **Resistance** counts the first organism of each patient in the period.
- **Organisms and Antibiotics** holds the lists, the standard and the alert rules of your hospital.

## 7. Step by step

### How do I enter a culture?

1. Open **Microbiology > Cultures** and open the received sample.
2. Choose the growth, add site, microscopy or a comment, and click **Save**.
3. Click **Add an organism**, choose it and enter S, I or R for each antibiotic that was tested. Click **Save the organism**.
4. Click **Give out a preliminary report** or **Give out the final report**. The ward sees nothing before that.

"Laboratory only" keeps a line off the report. That is not possible for a resistant one. The pathologist signs the final report.

### How do I correct a culture report?

1. If the report is signed, the pathologist revokes the signature first.
2. Open the culture, write the reason and click **Open again**.
3. Correct the entry, write in the comment what was corrected, and give out the final report again.

The earlier report stays readable.

### How do I read a culture report?

Open **Culture report** at the result, in the chart or at the order. S means sensitive, I intermediate and R resistant; the report names the standard of your laboratory. When a medicine of the patient is resistant, the doctor gets a critical alert, and a new order of it needs a reason. The report does not recommend a treatment.

### How do I see resistance over a period?

Open **Microbiology > Resistance**, choose dates and material and click **Show**. Only the first organism of each patient is counted, unless you choose all. "Few tests" marks a percentage that says little. **Download as CSV** saves the table.

### How do I maintain organisms and antibiotics?

Open **Microbiology > Organisms and Antibiotics**. The laboratory adds entries and the pathologist enters the standard. A pharmacist or pathologist clicks **Link a medicine** at an antibiotic; without a link there is no warning about resistance. An alert rule must be approved by a doctor or pathologist who did not write it.

### How do I decide about an organism found by a culture?

Open **Infection and Quality > Infection Control**. **Cultures that need a decision** stands at the top. Click **Open a case**, join an open case of the patient, or write the reason and click **No case**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Open** | Cultures | Opens the entry. |
| **Save** | Culture | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Add an organism** | Culture | Opens the form for a new entry, or saves it when you are already on the form. |
| **Change** | Culture | Opens the entry so that you can change it, or saves the change. |
| **Remove** | Culture | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Open again** | Culture | Opens the entry. |
| **All cultures** | Culture | Goes to the list. |
| **Save the organism** | Organism of a Culture | Saves this step with your name and the time. |
| **Back** | Organism of a Culture | Leaves the page without saving. |
| **Show** | Resistance | Shows only the rows that match your choice. Nothing is changed. |
| **Download as CSV** | Resistance | Saves the data as a file on your computer. |
| **Add** | Organisms and Antibiotics | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add the rule** | Organisms and Antibiotics | Opens the form for a new entry, or saves it when you are already on the form. |
| **Approve** | Organisms and Antibiotics | Records your decision with your name and the time. |

## 9. Important form fields

**Culture**

| Field | Required | Kind |
|---|---|---|
| Reason for the correction | Yes | text |
| Growth | No | choose from a list |
| Site of the sample | No | text |
| Microscopy | No | text |
| Comment on the report | No | text |

**Organism of a Culture**

| Field | Required | Kind |
|---|---|---|
| Organism | Yes | choose from a list |
| Amount | No | text |
| Meaning | No | choose from a list |
| Comment | No | text |

**Organisms and Antibiotics**

| Field | Required | Kind |
|---|---|---|
| New organism | Yes | text |
| New antibiotic | Yes | text |
| Standard and edition used for S, I and R | Yes | text |
| Name of the rule | Yes | text |
| Organism | Yes | choose from a list |
| Source | Yes | text |
| Group | No | text |
| Meaning of I | No | choose from a list |
| Resistant to | No | choose from a list |
| Isolation advised | No | tick box |
| Critical alert to the doctor | No | tick box |

## 10. Example

1. The laboratory receives a wound swab. After one day the technician enters the organism and gives out a preliminary report.
2. The next day the table of antibiotics is entered and the final report is given out. The pathologist signs it.
3. The patient already gets a medicine that is reported as resistant. The doctor receives a critical alert and changes the treatment.
4. The organism is on the alert list. Infection control opens a case and asks for isolation.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Cultures in work](../screenshots/cultures.png)

*Cultures in work. Page `/Microbiology`, signed in as Lab Technician.*

![Entering a culture](../screenshots/culture-entry.png)

*Entering a culture. Page `/Microbiology/Culture/{id}`, signed in as Lab Technician.*

![An organism with its table of antibiotics (invented content)](../screenshots/culture-isolate.png)

*An organism with its table of antibiotics (invented content). Page `/Microbiology/Isolate/{id}`, signed in as Lab Technician.*

![The report as the ward reads it (invented content)](../screenshots/culture-report.png)

*The report as the ward reads it (invented content). Page `/Microbiology/Report/{id}`, signed in as Doctor.*

![Resistance in a period (invented content)](../screenshots/resistance.png)

*Resistance in a period (invented content). Page `/Microbiology/Resistance`, signed in as Doctor.*

![Organisms, antibiotics, standard and alert rules of the hospital (invented content)](../screenshots/microbiology-lists.png)

*Organisms, antibiotics, standard and alert rules of the hospital (invented content). Page `/Microbiology/Lists`, signed in as Pathologist.*

![Infection control; a culture that needs a decision stands at the top](../screenshots/infection-control.png)

*Infection control; a culture that needs a decision stands at the top. Page `/InfectionControl`, signed in as Nurse.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| A resistant result must be on the report | It cannot be kept for the laboratory only. A sensitive or intermediate one can. |
| "Another person changed this culture" | Somebody saved it while your page was open. Open it again. |
| This culture has no final report yet | The pathologist can sign after the final report was given out. |
| "Write in the comment what was corrected" | A corrected report must say what is different from the earlier one. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Which organisms and antibiotics does the program bring?**

None. The hospital enters its own. The demo data hold invented ones.

**Does the program decide between S, I and R?**

No. The laboratory reads the test according to its standard and enters the result.

**Why does an order give no warning about resistance?**

The antibiotic must be linked to the medicine, and the culture must be a report given out in the last 30 days.

**Can a warning be passed over?**

Yes, with a reason, as with other critical notes at an order.

**Why does the overview say "few tests"?**

Fewer than 30 were tested. A percentage of so few says little.

**Can a report be changed?**

No. It is opened again with a reason and a corrected report is given out. Both stay.

> **Safety:** The program does not recommend an antibiotic. No warning does not mean that a medicine will work: it knows only the reports given out here and the links that your pharmacist has made.

## 15. Related modules

- [Laboratory (pathology)](module-laboratory.md)
- [Quality, safety and infection control](module-quality-safety.md)
- [Orders, results and clinical alerts](module-orders-results.md)
