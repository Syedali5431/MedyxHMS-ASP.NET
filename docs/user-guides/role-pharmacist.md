# Pharmacist guide

[All guides](INDEX.md)

You look after the medicines, check ward orders and hand out prescriptions.

## Your first day

1. Sign in and open **Pharmacy > Medicines**.
2. Open **Purchasing > Expiry Dates** to see what expires.
3. Open **Nursing > Medicine Round** to see orders that wait for your check.

## Your work, step by step

### Check ward orders

1. Open **Nursing > Medicine Round**.
2. Compare each new order with the allergies and the other medicines of the patient.
3. Click **Checked**. If something is wrong, call the doctor first.

![Medicine round](../screenshots/medicine-round.png)

*Medicine round. Page `/Emar`, signed in as Nurse.*

More: [Medication administration (eMAR)](module-medication-chart.md)

### Hand out a prescription

1. Open **Pharmacy > Prescriptions** and open the prescription.
2. Compare it with the package and hand out the medicine.
3. Print the receipt.

![Prescriptions](../screenshots/pharmacy-prescriptions.png)

*Prescriptions. Page `/Prescription`, signed in as Pharmacist.*

More: [Pharmacy](module-pharmacy.md)

### Add or change a medicine

1. Open **Pharmacy > Medicines** and click **Add Medicine**.
2. Enter the **generic name** too: allergy warnings use it.
3. Enter stock, minimum level and expiry date and save.

![Adding a medicine](../screenshots/pharmacy-medicine-form.png)

*Adding a medicine. Page `/Prescription/CreateMedicine`, signed in as Pharmacist.*

More: [Pharmacy](module-pharmacy.md)

### Order more

1. Open **Purchasing > Requests and Orders** and unfold **Request items**.
2. Enter the item and the quantity. Accounts or an administrator approve.

![Purchase requests and orders](../screenshots/purchasing.png)

*Purchase requests and orders. Page `/Procurement`, signed in as Admin.*

More: [Inventory and purchasing](module-inventory-purchasing.md)

### Check and release a medicine reference

1. Open **Patient Charts > Medicine Reference**. Import an edition only if your hospital holds the licence.
2. Somebody who did not import it checks the content and clicks **Approve**, then **Put in use**.
3. Click **Link medicines** and confirm the entry for each medicine.

![Medicine reference: imported lists with source, version and approval](../screenshots/medicine-reference.png)

*Medicine reference: imported lists with source, version and approval. Page `/MedicineReference`, signed in as Pharmacist.*

More: [Pharmacy](module-pharmacy.md), [Orders, results and clinical alerts](module-orders-results.md)

## Your menu

These pages are open to Pharmacist. Fewer pages appear when a module is switched off.

| Menu | Pages |
|---|---|
| (top level) | Dashboard, Notifications |
| Patient Charts | Charts, Care Decisions, Growth Charts, Orders, Order Sets, Medicine Comparison, Clinical Alerts, Alert Rules, Dose Limits, Medicine Reference |
| Patient Portal | Patient Messages |
| Nursing | Medicine Round |
| Microbiology | Resistance, Organisms and Antibiotics |
| Pharmacy | Prescriptions, Medicines, Controlled Medicines |
| Ambulance | Vehicles, Dispatch Log, New Dispatch |
| Staff Roster | Roster, My Shifts |
| Purchasing | Requests and Orders, Expiry Dates |
| Patients | Patient List, Add Patient |
| Birth / Death | Birth Records, Death Records, New Birth, New Death |
| Certificates | Overview, Birth Certificate, Death Certificate |
| Reports | Report Details |
| Inventory | Items, Transactions, Low Stock, Vendors, Purchase Bills, Record Consumption, Consumption Report |
| Messaging | Inbox, Sent, Compose |
| Download Center | Files |
| Bed Management | Bed Overview |
| Quality & Compliance | Report Incident, Incidents, Corrective Actions, Controlled Documents, Training Records, Equipment Register |
| System Management | Report List, Download Report, Theme Management |

## Not possible with this role

- You cannot create a prescription. Doctors do that.
- You cannot record a dose as given.
- MedyxHMS comes without interaction data. Your hospital can import a licensed reference or enter its own rules.

## Rules to remember

- Check the expiry date of the package in your hand, not only the one on the screen.
- A missing warning is not a guarantee.

## Questions

**Why is there no warning although the patient is allergic?**

The allergy may be written in other words than the generic name. Tell the doctor, so that the entry is corrected.

**Who validates alert rules?**

A doctor who did not write the rule.
