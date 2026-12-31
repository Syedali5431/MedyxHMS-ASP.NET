# Order sets

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Laboratory tests, examinations, medicines and procedures that belong together, written by one doctor, approved by another and ordered in one step.

## 2. Purpose

Nothing that belongs to a treatment is forgotten, and each line is still decided for the patient.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Order Sets | Patient Charts > Order Sets | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Writing, changing and approving: doctors. Nobody approves a version they wrote on.
- Using a set: doctors and nurses. The orders of a nurse wait for a doctor.
- Switching a set off: doctors and administrators. Switching it on again: doctors.
- Reading: also pharmacists and administrators.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Order Sets** shows the sets that can be used, and below them drafts, sets to approve and sets that are switched off.
- A **set** shows all versions, how often it was placed in the last 90 days and how often each line was left out.
- The page **Use this set** shows every line with the notes of the checks before anything is ordered.
- After placing, a page lists the orders, what was changed and what was left out.

## 7. Step by step

### How do I use an order set?

1. Open the ward page, the emergency visit or the chart of the patient and click **Order set**. Then click **Use this set**.
2. Remove the tick from every line this patient does not need. Lines that are ordered already cannot be ticked.
3. Read the notes under the medicines. Enter each dose marked **to be decided**.
4. Write the reason and click **Place the ticked orders**.

Every line goes through the same checks as a single order. If one line needs a correction, nothing is ordered yet and what you typed stays. Only a doctor can continue in spite of an alert, with a reason. The set of a nurse waits for a doctor, who can authorise all its lines together.

### How do I write or approve an order set?

1. As a doctor open **Patient Charts > Order Sets** and click **Write a set**. Enter the name, for which patients it is meant and the clinical source.
2. Click **Add a line** for each test, examination, medicine or procedure.
3. Click **Send for approval**.
4. A doctor who did not write on it opens the set, reads it, enters the date of the next review and clicks **Approve**, or **Send back** with a reason.

An approved set is not changed: start a new version. The old one stays in use until the new one is approved. An administrator or a doctor can switch a set off at once. MedyxHMS brings no sets of its own.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **All sets** | Versions of an Order Set | Goes to the list. |
| **Approve** | Versions of an Order Set | Records your decision with your name and the time. |
| **Back** | Write an Order Set | Leaves the page without saving. |
| **All versions** | Draft of an Order Set | Goes to the list. |
| **Add a line** | Draft of an Order Set | Opens the form for a new entry, or saves it when you are already on the form. |
| **Change** | Draft of an Order Set | Opens the entry so that you can change it, or saves the change. |
| **Remove** | Draft of an Order Set | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Save** | Draft of an Order Set | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Save the line** | Line of an Order Set | Saves this step with your name and the time. |
| **Cancel** | Place an Order Set | Leaves the page without saving. |
| **Authorise the waiting orders** | Orders of a Set | Records your decision with your name and the time. |
| **All orders of the patient** | Orders of a Set | Goes to the list. |

## 9. Important form fields

**Versions of an Order Set**

| Field | Required | Kind |
|---|---|---|
| Start a new version, because | Yes | text |
| Switch the set off, because | Yes | text |
| What did you check? | Yes | text |
| Next review by | Yes | date |
| Back to a draft, because | Yes | text |

**Write an Order Set**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| For which patients, and for which not | Yes | text |
| Clinical source | Yes | text |

**Draft of an Order Set**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| For which patients, and for which not | Yes | text |
| Clinical source | Yes | text |
| Give up this draft, because | Yes | text |

**Line of an Order Set**

| Field | Required | Kind |
|---|---|---|
| Laboratory test | Yes | choose from a list |
| Examination | Yes | choose from a list |
| Procedure or care | Yes | text |
| Medicine | Yes | choose from a list |
| What is ordered? | No | choose from a list |
| Priority | No | choose from a list |
| Route | No | choose from a list |
| Days (empty: until stopped) | No | number |
| Dose | No | text |
| How often | No | text |
| At which times | No | text |
| Only as needed, without fixed times | No | tick box |
| Instructions for the nurse | No | text |
| Advice for the person who orders (optional) | No | text |

The form has 1 more optional or less used fields.

**Place an Order Set**

| Field | Required | Kind |
|---|---|---|
| Reason for the orders | Yes | text |
| Dose | No | text |
| How often | No | text |
| Times | No | text |
| Priority | No | choose from a list |
| Reason for ordering it in spite of the alert | No | text |
| Start of the medicines | No | date and time |

## 10. Example

1. Two doctors agree on a set, based on the guideline of the hospital. One writes it, the other reads and approves it.
2. On the ward a nurse opens the patient, clicks **Order set** and takes away the tick of an examination that was done yesterday.
3. The doctor opens the notice, reads the orders and authorises them together.
4. After three months the doctors see that one line is left out most of the time. They start a new version without it.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Order sets that can be used, and those that wait for an approval (invented content)](../screenshots/order-sets.png)

*Order sets that can be used, and those that wait for an approval (invented content). Page `/OrderSets`, signed in as Doctor.*

![Placing a set: every line can be left out, the notes of the checks are at the line](../screenshots/order-set-place.png)

*Placing a set: every line can be left out, the notes of the checks are at the line. Page `/OrderSets/Place/{id}?patientId={id}`, signed in as Doctor.*

![The orders of a set, with what was changed and left out](../screenshots/order-set-placed.png)

*The orders of a set, with what was changed and left out. Page `/OrderSets/Placed/{id}`, signed in as Doctor.*

![Writing a set](../screenshots/order-set-draft.png)

*Writing a set. Page `/OrderSets/Edit/{id}`, signed in as Doctor.*

![A second doctor approves a set or sends it back](../screenshots/order-set-approve.png)

*A second doctor approves a set or sends it back. Page `/OrderSets/Details/{id}`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Nothing was ordered yet" | At least one line needs a correction or a decision. It has a red border. The others were not ordered either. |
| "A doctor who did not write on this version must approve it" | Everybody who added or changed a line counts as an author. |
| "There is a newer version of this order set" | It was approved while your page was open. Open the set again. |
| "There are notes about your choice that you have not seen" | You ticked another line, or something was ordered meanwhile. Read the notes and place the orders again. |
| "Already ordered and not finished" | The patient has an open order for this test or examination. It is not ordered twice. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Which sets does the program bring?**

None. The hospital writes its own. The demo data hold two invented ones.

**Can I change the dose for one patient?**

Yes, also how often, the times and the priority. The change is written down beside the order.

**Can a line be left without a dose?**

Yes, when the dose depends on the patient. It must then be entered each time.

**Are medicines of the same set compared with each other?**

Yes, in the same way as with the current medicines of the patient.

**What happens on the day of the review?**

The authors and the approving doctor are told once, and the page shows that the review is due. The set can still be used.

**Can I cancel all orders of a set together?**

No. Each one is an ordinary order and is cancelled for itself.

> **Safety:** A set is a proposal, not a decision. The program does not know whether the content is right: the hospital answers for every set. The checks know only the recorded allergies, the current medicines and the rules and reference data that the hospital has put in use.

## 15. Related modules

- [Orders, results and clinical alerts](module-orders-results.md)
- [Medication administration (eMAR)](module-medication-chart.md)
- [Home medicines and medicine comparison](module-home-medicines.md)
