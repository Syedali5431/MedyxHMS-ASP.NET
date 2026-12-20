# Insurance claims (TPA)

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Insurance providers, claims, every step until settlement, and rejections.

> **Not included:** Sending claims to insurers electronically.

## 2. Purpose

Follow each claim until the money has arrived.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| TPA Management | TPA Management > Providers | SuperAdmin, Admin, Doctor, Receptionist |
| TPA Claims | TPA Management > Claims | SuperAdmin, Admin, Doctor, Receptionist |
| New TPA Claim | TPA Management > New Claim | SuperAdmin, Admin, Doctor, Receptionist |
| Add TPA Provider | TPA Management > Add Provider | SuperAdmin, Admin |
| Insurance Claims | Insurance Claims > Claims | SuperAdmin, Admin, Receptionist, Accountant |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Adding or changing insurers: Admin or SuperAdmin.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **TPA Management**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Claims** lists claims by status with the number of days they wait.
- A claim shows the allowed next steps and its history.

## 7. Step by step

### How do I make an insurance claim?

1. Open **TPA Management > New Claim**.
2. Choose the TPA provider and the patient, and enter claim date and amount. Choose the bill the claim belongs to.
3. Click **Submit Claim**.

### How do I follow up an insurance claim?

1. Open **Insurance Claims > Claims** and open the claim.
2. Choose the next step: submitted, under review, approved, rejected, settled or cancelled. Enter the amount or details the step asks for.

A claim only moves one step at a time. The approved amount cannot be higher than the claimed amount. A rejected claim can be corrected and submitted again. The page keeps the history of every step.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Add TPA Provider** | TPA Management | Opens the form for a new entry, or saves it when you are already on the form. |
| **Edit** | TPA Management | Opens the entry so that you can change it, or saves the change. |
| **New Claim** | TPA Claims | Opens the form for a new entry, or saves it when you are already on the form. |
| **Update** | TPA Claims | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Submit Claim** | New TPA Claim | Saves this step with your name and the time. |
| **Cancel** | New TPA Claim | Leaves the page without saving. |
| **Save** | Add TPA Provider | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **All claims** | Claim details | Goes to the list. |
| **Approved** | Claim details | Records your decision with your name and the time. |
| **Rejected** | Claim details | Stops the entry. A reason is usually required. |

## 9. Important form fields

**New TPA Claim**

| Field | Required | Kind |
|---|---|---|
| TPA Provider | Yes | choose from a list |
| Patient | Yes | choose from a list |
| Claim Date | Yes | date |
| Claimed Amount | Yes | number |
| Bill | No | choose from a list |
| Initial Status | No | choose from a list |
| Remarks | No | text |

**Add TPA Provider**

| Field | Required | Kind |
|---|---|---|
| Provider Name | Yes | text |
| Code | No | text |
| Insurance Network / Insurer | No | text |
| Contact Person | No | text |
| Contact Phone | No | text |
| Contact Email | No | e-mail address |
| Address | No | text |
| Active | No | tick box |
| Notes | No | text |

**Claim details**

| Field | Required | Kind |
|---|---|---|
| Amount | Yes | number |
| Reason | Yes | text |

## 10. Example

1. The accountant creates the claim from the bill and submits it.
2. The insurer asks questions: status under review.
3. It is approved for a lower amount, and settled when the money arrives.
4. A rejected claim is corrected and submitted again with a note on what changed.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Insurance claims by status](../screenshots/insurance-claims.png)

*Insurance claims by status. Page `/Claims`, signed in as Accountant.*

![Creating a claim](../screenshots/insurance-claim-form.png)

*Creating a claim. Page `/Tpa/CreateClaim`, signed in as Admin.*

![A claim with its history](../screenshots/insurance-claim-details.png)

*A claim with its history. Page `/Claims/Details/{id}`, signed in as Accountant.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| A claim that is pending cannot become settled | Claims move step by step. |
| "Enter an amount from 0.01 to …" | Not more than claimed, and not more than approved. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Are claims sent to the insurer electronically?**

No. Send them the way your insurer requires and record the steps here.

## 15. Related modules

- [Billing and finance](module-billing.md)
- [Patients and registration](module-patients.md)
