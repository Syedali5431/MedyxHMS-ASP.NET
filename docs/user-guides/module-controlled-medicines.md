# Controlled medicines

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

A register for each controlled medicine in the pharmacy, on each ward and in other places, signed by two people, with a running balance and counts.

## 2. Purpose

Every unit can be followed from the delivery to the patient, and a missing one is noticed at the next count.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Controlled Medicines | Pharmacy > Controlled Medicines | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Reading the registers: doctors, nurses, pharmacists and administrators.
- Writing and counting: doctors, nurses and pharmacists, always with a second one of them. When the pharmacy is involved, and for every correction, one of the two must be a pharmacist.
- Deciding what is controlled, adding places, settling differences and checking doses without a second person: pharmacists and administrators.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Pharmacy**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Controlled Medicines** lists the places with the state of the count, the differences that are not settled and the doses without a second person.
- A **place** shows its registers and the last counts.
- A **register** shows every entry with balance, patient and the two people; it can be printed for a period.
- **Medicines and places** holds the decision which medicines are controlled.
- The medication chart asks for the register when a dose of a controlled medicine is recorded.

## 7. Step by step

### How do I write in the register of controlled medicines?

1. Open **Pharmacy > Controlled Medicines**, then the place and the medicine.
2. Open what you want to do: **Delivery received**, **Give out to a patient**, **Send to a ward or another place**, **Dose that is not on the medication chart** or **Discard**.
3. Fill in the fields.
4. The second person enters their own user name and password. Click **Save**.

Each entry shows the balance after it. The pharmacy stock follows the register of the pharmacy. With the pharmacy, one of the two people must be a pharmacist. A wrong entry is never deleted: use **Correct an entry** with its number.

### How do I give a dose of a controlled medicine?

1. Open the medication chart of the patient and click **Record dose** or **Record as-needed dose**.
2. Under **Taken from** choose the register. The register of the patient's ward is chosen already.
3. Enter **Taken out** and, when a part was destroyed, **Of that discarded**.
4. The second person enters their own user name and password. Click **Save**.

The dose is on the chart and in the register at the same time. If nobody can sign, tick **Nobody can sign now** and write why. The pharmacist and the administrator are told and check the entry. For the patient's own supply choose **Not from a register** and write the reason.

### How do I count the controlled medicines?

1. Open **Pharmacy > Controlled Medicines** and click **Count now** beside the place.
2. Count together with a second person and enter every number, also 0. The page does not show the expected number.
3. The second person enters their own user name and password. Click **Save the count**.

If a number differs, the pharmacist and the administrator are told and the register stays as it is. Look first for a dose that was not written down and add it. Then a pharmacist or an administrator who did not count clicks **Settle**, counts again with a second person and writes the explanation.

### How do I mark a medicine as controlled?

1. As a pharmacist or administrator open **Pharmacy > Controlled Medicines** and click **Medicines and places**.
2. Under **Mark a medicine as controlled** choose the medicine, enter what is counted (tablet, ampoule) and the stock counted now. A second person signs.
3. Under **Places** add each ward, or another place such as theatre, and choose how often it is counted.

MedyxHMS brings no list of controlled medicines: the hospital decides, following the law of its country. After that the stock on the medicine page is locked.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **All places** | Place of Controlled Medicines | Goes to the list. |
| **Open register** | Place of Controlled Medicines | Opens the entry. |
| **Print** | Register of a Controlled Medicine | Opens a version for the printer. |
| **Show** | Register of a Controlled Medicine | Shows only the rows that match your choice. Nothing is changed. |
| **Save** | Register of a Controlled Medicine | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Save the count** | Count of Controlled Medicines | Saves this step with your name and the time. |
| **Back** | Count of Controlled Medicines | Leaves the page without saving. |
| **Mark as controlled** | Controlled Medicines and Places | Saves this step with your name and the time. |
| **Add place** | Controlled Medicines and Places | Opens the form for a new entry, or saves it when you are already on the form. |

## 9. Important form fields

**Register of a Controlled Medicine**

| Field | Required | Kind |
|---|---|---|
| Quantity | Yes | number |
| Supplier | Yes | text |
| Delivery note or invoice | Yes | text |
| Prescribed by | Yes | text |
| Dose | Yes | text |
| How often | Yes | text |
| Days | Yes | number |
| Reason | Yes | text |
| Entry no. | Yes | number |
| Balance changes by | Yes | number |
| What was wrong | Yes | text |
| From | No | date |
| To | No | date |
| Second person: user name | No | text |

The form has 3 more optional or less used fields.

**Count of Controlled Medicines**

| Field | Required | Kind |
|---|---|---|
| Counted quantity of each medicine | Yes | number |
| Note | No | text |
| Second person: user name | No | text |
| Second person: password | No | password |

**Controlled Medicines and Places**

| Field | Required | Kind |
|---|---|---|
| Medicine of the pharmacy | Yes | choose from a list |
| Counted in | Yes | text |
| Stock counted now | Yes | number |
| Reason | Yes | text |
| Class in the law | No | text |
| Second person: user name | No | text |
| Second person: password | No | password |
| Ward | No | choose from a list |
| Name of another place | No | text |
| Count | No | choose from a list |
| Count in Pharmacy | No | choose from a list |
| Count in General Female Ward | No | choose from a list |
| Use of General Female Ward | No | choose from a list |
| Count in ICU | No | choose from a list |

The form has 1 more optional or less used fields.

## 10. Example

1. The pharmacist sends 20 tablets to a ward. The nurse who receives them signs with their own password. Both registers have an entry.
2. A nurse gives one tablet on the medication chart. A second nurse signs. The balance of the ward is 19.
3. At the change of shift two nurses count 18. The pharmacist and the administrator are told.
4. A dose that was not written down is found and added. The pharmacist counts again with a nurse and settles the difference.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Controlled medicines: places, counts and open points](../screenshots/controlled-medicines.png)

*Controlled medicines: places, counts and open points. Page `/ControlledMedicines`, signed in as Pharmacist.*

![Register of a ward with the balance after each entry (invented medicine)](../screenshots/controlled-register.png)

*Register of a ward with the balance after each entry (invented medicine). Page `/ControlledMedicines/Register/{id}`, signed in as Nurse.*

![Counting with a second person](../screenshots/controlled-count.png)

*Counting with a second person. Page `/ControlledMedicines/Count/{id}`, signed in as Nurse.*

![A dose of a controlled medicine on the medication chart (invented medicine)](../screenshots/controlled-dose.png)

*A dose of a controlled medicine on the medication chart (invented medicine). Page `/Emar/Chart/{id}`, signed in as Nurse.*

![Which medicines are controlled, and where they are kept](../screenshots/controlled-setup.png)

*Which medicines are controlled, and where they are kept. Page `/ControlledMedicines/Medicines`, signed in as Pharmacist.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "The user name or password of the second person is not right" | Nothing was saved. The second person types their own data again. Too many wrong passwords lock the account, as at the sign-in page. |
| "One of the two people must be a pharmacist" | The pharmacy is involved, or an entry is corrected. |
| "cannot be taken. Count the medicine" | The register shows less than you want to take. Count, and look for a delivery that was not written down. |
| "is a controlled medicine. It is given out under" | The usual prescription page cannot give out this medicine. Use its register in the pharmacy. |
| "Somebody who did not take part in the count" | A person cannot settle a difference of their own count. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Which medicines are controlled?**

Those your hospital marks. The program brings no list, because the law differs from country to country.

**Can an entry be deleted or changed?**

No. A correction is a new entry that names the wrong one.

**What if nobody can sign as second person?**

Only for a dose on the medication chart: tick the box and write why. A pharmacist or an administrator checks the entry.

**Is the second person signed in?**

No. The password only confirms the signature.

**Can somebody who signs in with the account of the organisation be the second person?**

Only when the account also has a password in MedyxHMS.

**Why does the page not show the expected number when I count?**

So that everybody really counts.

> **Safety:** The register in the program does not replace a register that the law asks for in another form. The hospital decides with its pharmacist and lawyer whether it may be used instead. An entry says what people wrote down; it does not prove what happened.

## 15. Related modules

- [Pharmacy](module-pharmacy.md)
- [Medication administration (eMAR)](module-medication-chart.md)
- [Nursing](module-nursing.md)
