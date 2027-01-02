# Pharmacy

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Medicines, stock, prescriptions, pharmacy bills, the check of ward orders and the medicine reference behind the safety alerts.

## 2. Purpose

Know what is in stock, what expires, and dispense against a prescription.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Prescriptions | Pharmacy > Prescriptions | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Medicines | Pharmacy > Medicines | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Medicine Round | Nursing > Medicine Round | SuperAdmin, Admin, Doctor, Nurse, Pharmacist |
| Medicine Reference | Patient Charts > Medicine Reference | SuperAdmin, Admin, Doctor, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Creating a prescription: Doctor, Staff, Admin or SuperAdmin. Pharmacists cannot create one.
- Continuing in spite of an alert: doctors only. General staff see that there is an alert, not what it says about the patient.
- Adding or changing medicines: Pharmacist, Admin or SuperAdmin.
- Medicine reference: Pharmacist, Doctor, Admin or SuperAdmin. The person who imports a reference cannot approve it.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Pharmacy**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Medicine reference** (from the alert rules or the menu) holds the lists that alerts use, with source, version and approval.
- **Medicines** shows stock, minimum level and expiry.
- **Prescriptions** lists prescriptions; opening one shows the receipt. Doctors write them, pharmacists add medicines.

## 7. Step by step

### How do I check pharmacy stock?

1. Open **Pharmacy > Medicines**.
2. Search for the medicine. The list shows stock quantity, minimum level and expiry date.
3. Click the medicine for its details.

The **Expiry Medicine Report** in the Reports Workspace lists medicines that expire soon.

### How do I add a medicine or change its stock?

1. Open **Pharmacy > Medicines** and click **Add Medicine**.
2. Enter name, dosage form, unit price, stock quantity, minimum stock level and expiry date. Add generic name, strength and batch number: alerts use the generic name.
3. Click **Add Medicine**.

To change an existing medicine open it, click **Edit**, and then **Save Changes**.

### How do I create a prescription?

1. Open **Pharmacy > Prescriptions** and click **New Prescription**.
2. Choose the pharmacy bill, or a new bill, and the patient.
3. Choose the medicine and enter dosage, frequency, duration and quantity. Write the dosage as a number and a unit, for example 500 mg or 1 tablet.
4. Click **Create Prescription**.

The program compares the medicine with the allergies, the open orders, the prescriptions whose days are not over, and the rules and dose limits of the hospital. If an alert needs a decision, nothing is saved yet. Choose another medicine or, as a doctor, enter the reason why you continue. Other people ask a doctor. All alerts and the reason stay on the page of the prescription.

**Dose not checked** means that the program could not compare the dose, for example with the frequency *As needed*. Check the dose yourself. A medicine without a dose limit is not checked either; the message after saving says so.

Doctors, general staff and administrators create prescriptions. Pharmacists open them to hand out the medicine and print the receipt.

For a patient on a ward use **Orders** instead, so that the nurses see the medicine on the medication chart.

### How do I check a medicine order as a pharmacist?

Open **Nursing > Medicine Round**. Orders that no pharmacist has checked yet are listed with a **Checked** button. Compare the order with the patient's allergies and other medicines, then click **Checked**. Your name and the time are stored with the order.

### How do I record a payment for medicines?

1. Open **Pharmacy > Prescriptions** and open the prescription.
2. Under **Pharmacy bill** the page shows the total, what is paid and what is owed.
3. Enter the amount, choose how it was paid and click **Record payment**.

A part of the amount is possible, more than is owed is not. Pharmacists, general staff and administrators record payments. Reports show this money on the day of the bill.

### How do I print a pharmacy receipt?

Open **Pharmacy > Prescriptions**, open the prescription and click **Pharmacy Bill Receipt**. **Print** prints the prescription itself.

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

### How do I see which items expire soon?

Open **Purchasing > Expiry Dates**, enter the number of days and click **Show**. The list shows batches of supplies and medicines.

### Why is there no interaction alert for two medicines?

An alert appears only when your hospital has an approved rule or a medicine reference in use, and when the medicines are linked to it. No alert does not mean that a combination is safe. Check with a pharmacist, and tell the person responsible for the **Alert Rules**.

### How do I import a medicine reference?

1. Open **Patient Charts > Medicine Reference** and choose the **Reference file** under **Import an edition**.
2. Confirm that the hospital holds a licence for the data and click **Import**.
3. A doctor or pharmacist who did not import it checks the content and clicks **Approve**, then **Put in use**.
4. Click **Link medicines** and confirm which entry belongs to which medicine of the hospital.

### How do I verify an allergy?

1. Open the patient under **Patient Charts > Charts** and find the allergy.
2. Click **More**, choose **Verified** or **Refuted**, enter what it is based on and click **Verify**.

Doctors and pharmacists can verify. To remove a wrong allergy choose **Entered in error** and give a reason: it stays in the history.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **New Prescription** | Prescriptions | Opens the form for a new entry, or saves it when you are already on the form. |
| **Search** | Prescriptions | Shows only the rows that match your choice. Nothing is changed. |
| **Clear** | Prescriptions | Removes the filters and shows everything again. |
| **View** | Prescriptions | Opens the entry. |
| **Delete** | Prescriptions | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Cancel** | Create Prescription | Leaves the page without saving. |
| **Create Prescription** | Create Prescription | Opens the form for a new entry, or saves it when you are already on the form. |
| **Print** | Prescription | Opens a version for the printer. |
| **Pharmacy Bill Receipt** | Prescription | Opens a version for the printer. |
| **Add Medicine** | Medicines | Opens the form for a new entry, or saves it when you are already on the form. |
| **Reset** | Medicines | Removes the filters and shows everything again. |
| **Edit** | Medicines | Opens the entry so that you can change it, or saves the change. |
| **Back to Medicines** | Add Medicine | Goes to the list. |
| **Save Changes** | Edit Medicine | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Open chart** | Medicine Round | Opens the entry. |
| **Import** | Medicine Reference | Sends a file to the system. |
| **Confirm** | Link Medicines | Records your decision with your name and the time. |

## 9. Important form fields

**Create Prescription**

| Field | Required | Kind |
|---|---|---|
| Pharmacy Bill | Yes | choose from a list |
| Patient | Yes | text |
| Medicine | Yes | choose from a list |
| Dosage | Yes | text |
| Frequency | Yes | choose from a list |
| Duration (days) | Yes | number |
| Quantity | Yes | number |
| Unit Price | Yes | number |
| Instructions | No | text |

**Prescription**

| Field | Required | Kind |
|---|---|---|
| Amount paid | Yes | number |
| Paid by | Yes | choose from a list |

**Add Medicine**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| Dosage Form | Yes | text |
| Unit Price | Yes | number |
| Stock Quantity | Yes | number |
| Minimum Stock Level | Yes | number |
| Expiry Date | Yes | date |
| Generic Name | No | text |
| Category | No | text |
| Strength | No | text |
| Manufacturer | No | text |
| Batch Number | No | text |
| Active | No | tick box |

**Medicine Reference**

| Field | Required | Kind |
|---|---|---|
| Reference file (JSON, at most 30 MB) | Yes | file |
| The hospital holds a licence that allows using this data in its clinical system. | No | tick box |

**Link Medicines**

| Field | Required | Kind |
|---|---|---|
| Code system | Yes | text |
| Code | Yes | text |
| Only without link | No | text |

## 10. Example

1. The pharmacist opens **Medicines** and sees that one is below its minimum level.
2. The pharmacist asks for more under **Purchasing > Requests and Orders**.
3. A doctor has written a prescription. The pharmacist opens it under **Prescriptions**, hands out the medicine and prints the receipt.
4. The pharmacist opens **Medicine Round** and clicks **Checked** for new ward orders.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Medicines with stock and expiry](../screenshots/pharmacy-medicines.png)

*Medicines with stock and expiry. Page `/Prescription/Medicines`, signed in as Pharmacist.*

![Prescriptions](../screenshots/pharmacy-prescriptions.png)

*Prescriptions. Page `/Prescription`, signed in as Pharmacist.*

![Creating a prescription](../screenshots/pharmacy-prescription-form.png)

*Creating a prescription. Page `/Prescription/Create`, signed in as Doctor.*

![A prescription with its bill and a payment](../screenshots/pharmacy-bill-payment.png)

*A prescription with its bill and a payment. Page `/Prescription/Details/{id}`, signed in as Pharmacist.*

![Adding a medicine](../screenshots/pharmacy-medicine-form.png)

*Adding a medicine. Page `/Prescription/CreateMedicine`, signed in as Pharmacist.*

![Medicine reference: imported lists with source, version and approval](../screenshots/medicine-reference.png)

*Medicine reference: imported lists with source, version and approval. Page `/MedicineReference`, signed in as Pharmacist.*

![Linking the medicines of the hospital to the reference](../screenshots/medicine-links.png)

*Linking the medicines of the hospital to the reference. Page `/MedicineReference/Links`, signed in as Pharmacist.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Not enough … in stock" | The quantity is higher than the stock. Check the batch or enter the delivery first. |
| "An alert needs the decision of a doctor" | Nothing was saved. Choose another medicine, or ask a doctor to write the prescription. |
| "The alerts are not the ones your reason was written for" | The medicine or the record changed. Read the alerts again and confirm the reason. |
| "Dose not checked" | The reason stands in the message. Check the dose yourself. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Why does the alert not find a medicine?**

Enter the generic name of the medicine. Alerts compare generic names.

**Does MedyxHMS come with a list of interactions?**

No. The hospital imports a list it is licensed to use, and a second qualified person approves it. Until then there are no interaction alerts.

> **Safety:** No alert does not mean that a combination is safe. The reference must be approved by qualified staff before it is used for patients.

## 15. Related modules

- [Medication administration (eMAR)](module-medication-chart.md)
- [Orders, results and clinical alerts](module-orders-results.md)
- [Inventory and purchasing](module-inventory-purchasing.md)
