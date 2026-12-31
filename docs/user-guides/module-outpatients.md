# Outpatients (OPD) and referrals

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Consultations of patients who do not stay overnight, and referrals to other doctors or hospitals.

## 2. Purpose

Record symptoms, diagnosis, treatment and fee of a visit in one place.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| OPD | OPD > OPD Visits | SuperAdmin, Admin, Doctor |
| Create OPD Visit | OPD > New OPD Visit | SuperAdmin, Admin, Doctor |
| Referrals & TPA | Referral > Referrals | SuperAdmin, Admin, Doctor |
| Create Referral | Referral > Create Referral | SuperAdmin, Admin, Doctor |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **OPD**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **OPD Visits** lists the visits with **Edit** and **View Details**.
- The visit form has the patient and doctor at the top and the medical part below.

## 7. Step by step

### How do I record an outpatient (OPD) visit?

1. Open **OPD > New OPD Visit**.
2. Choose the patient and the doctor, and enter visit date, consultation fee and symptoms.
3. Add diagnosis, treatment and prescription if they are known already.
4. Choose the payment status and click **Create Visit**. **Pending** makes an open bill. Choose **Paid** only when you have received the money: it is booked on the bill as cash. **Waived** makes no bill.

### How do I change or print an OPD visit?

Open **OPD > OPD Visits** and find the visit. **Edit** changes diagnosis, treatment, prescription, notes and payment status. If the visit has a bill, its payment status follows the bill: record the payment on the bill and the visit shows **Paid**. **View Details** has the **Print Slip** button. A visit with a diagnosis, treatment or notes can only be deleted by an administrator.

### How do I refer a patient to another doctor or hospital?

1. Open **Referral > Create Referral**.
2. Choose the patient and enter who the patient is referred to, the date and the reason.
3. Add the insurance provider and policy if it applies.
4. Click **Save Referral**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **New OPD Visit** | OPD | Opens the form for a new entry, or saves it when you are already on the form. |
| **Filter** | OPD | Shows only the rows that match your choice. Nothing is changed. |
| **Reset** | OPD | Removes the filters and shows everything again. |
| **View Details** | OPD | Opens the entry. |
| **Edit** | OPD | Opens the entry so that you can change it, or saves the change. |
| **Delete** | OPD | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Cancel** | Create OPD Visit | Leaves the page without saving. |
| **Create Visit** | Create OPD Visit | Opens the form for a new entry, or saves it when you are already on the form. |
| **Back to List** | OPD Visit Details | It leaves the page without saving what you entered. Buttons that cancel a record say so, for example **Cancel order** or **Cancel booking**, and usually ask for a reason. |
| **Print Slip** | OPD Visit Details | Opens a version for the printer. |
| **Update Visit** | Edit OPD Visit | Opens the entry so that you can change it, or saves the change. |
| **Create Referral** | Referrals & TPA | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save** | Referrals & TPA | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Back** | Create Referral | Leaves the page without saving. |
| **Save Referral** | Create Referral | Saves this step with your name and the time. |

## 9. Important form fields

**Create OPD Visit**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | text |
| Doctor | Yes | choose from a list |
| Visit Date | Yes | date and time |
| Consultation Fee | Yes | number |
| Symptoms | Yes | text |
| Payment Status | Yes | choose from a list |
| Diagnosis | No | text |
| Treatment | No | text |
| Prescription | No | text |
| Notes | No | text |

**Create Referral**

| Field | Required | Kind |
|---|---|---|
| Referred to | Yes | text |
| Referral date | Yes | date |
| Patient | No | text |
| Referral type | No | choose from a list |
| TPA provider | No | text |
| TPA policy number | No | text |
| Approved amount | No | number |
| Status | No | choose from a list |
| Referral reason | No | text |
| Notes | No | text |

## 10. Example

1. The doctor opens **OPD > New OPD Visit** and chooses the patient.
2. The doctor enters symptoms, diagnosis and treatment and clicks **Create Visit**.
3. For a blood test the doctor opens the patient chart and clicks **New order**.
4. The receptionist prints the slip and takes the fee under **Billing**.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Outpatient visits](../screenshots/opd-visits.png)

*Outpatient visits. Page `/OPD`, signed in as Doctor.*

![Recording an outpatient visit](../screenshots/opd-visit-form.png)

*Recording an outpatient visit. Page `/OPD/Create`, signed in as Doctor.*

![Referrals](../screenshots/referrals.png)

*Referrals. Page `/Referral`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Please choose a doctor" | The doctor is required. Doctors are staff with the role Doctor. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Where do I prescribe?**

Use **Patient Charts > Orders** for tests and ward medicines, and **Pharmacy > Prescriptions** for medicines to take home.

## 15. Related modules

- [Appointments](module-appointments.md)
- [Orders, results and clinical alerts](module-orders-results.md)
- [Pharmacy](module-pharmacy.md)
- [Billing and finance](module-billing.md)
