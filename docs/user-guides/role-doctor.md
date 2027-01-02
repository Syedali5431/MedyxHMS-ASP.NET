# Doctor guide

[All guides](INDEX.md)

You see patients, order tests and medicines, read results and write notes. The patient chart is the centre of your work.

## Your first day

1. Sign in and look at **Patient Charts** in the menu.
2. Open **Results to Review**. Results that nobody has seen wait there.
3. Open **Orders** and look at **To authorise**: orders that nurses entered for you.

## Your work, step by step

### See a patient

1. Open **Patient Charts > Charts** and find the patient.
2. Read the strip at the top: name, age and **allergies**.
3. Open **Notes and forms**, write your note and sign it.
4. Record an outpatient visit under **OPD > New OPD Visit**.

![Patient chart: the banner always shows the allergies](../screenshots/patient-chart.png)

*Patient chart: the banner always shows the allergies. Page `/ClinicalChart/Chart/{id}`, signed in as Doctor.*

More: [Patient chart (electronic health record)](module-patient-chart.md), [Outpatients (OPD) and referrals](module-outpatients.md)

### Order a test or a medicine

1. On the chart click **New order** and choose laboratory, imaging, medicine or procedure.
2. Read the warnings. For an allergy choose something else, or enter your reason.
3. Click **Place order**.

![Writing an order](../screenshots/clinical-order-form.png)

*Writing an order. Page `/Orders/Create?patientId={id}`, signed in as Doctor.*

More: [Orders, results and clinical alerts](module-orders-results.md)

### Review results

1. Open **Results to Review**. Critical results come first.
2. Enter what you did and click **Reviewed**.

![Results waiting for review](../screenshots/results-review.png)

*Results waiting for review. Page `/Results`, signed in as Doctor.*

More: [Orders, results and clinical alerts](module-orders-results.md)

### Treat an emergency patient

1. Open **Emergency > Emergency Board** and open the visit.
2. Start the treatment, order tests and write notes.
3. Decide: discharge, admit or transfer.

![An emergency visit with triage, treatment and decision](../screenshots/emergency-visit.png)

*An emergency visit with triage, treatment and decision. Page `/Emergency/Details/{id}`, signed in as Doctor.*

More: [Emergency department](module-emergency.md)

### Admit and discharge

1. Open **IPD > New Admission** and choose patient, ward and free bed.
2. At the end of the stay click **Discharge Patient**, complete the report and print it.

![Admitting a patient](../screenshots/ipd-admission-form.png)

*Admitting a patient. Page `/IPD/Create`, signed in as Doctor.*

More: [Inpatients, beds and discharge](module-inpatients.md)

### Book an operation

1. Open **Operation Theatre** and look at the free times under **Availability**.
2. Click **Book OT** and fill in the form. The system refuses double bookings.
3. Before the operation the team completes the safety checklist.

![Free and booked theatre times](../screenshots/theatre-availability.png)

*Free and booked theatre times. Page `/OperationTheatre/Availability`, signed in as Doctor.*

More: [Operation theatre](module-operation-theatre.md)

### See a patient by video

1. Open **Live Consultation** and open the visit.
2. Click **Open the room** and allow camera and microphone.
3. Click **Let the patient in**. At the end click **Finish** and write the summary.

![A video consultation with consent and history](../screenshots/telemedicine-session.png)

*A video consultation with consent and history. Page `/LiveConsultation/Details/{id}`, signed in as Admin.*

More: [Telemedicine (live consultation)](module-telemedicine.md)

## Your menu

These pages are open to Doctor. Fewer pages appear when a module is switched off.

| Menu | Pages |
|---|---|
| (top level) | Dashboard, Notifications |
| Patient Charts | Charts, Care Decisions, Growth Charts, Growth References, Drafts of Notes, Orders, Order Sets, Medicine Comparison, Results to Review, Clinical Alerts, Alert Rules, Dose Limits, Medicine Reference, Languages |
| Patient Portal | Patient Messages, Parents and Carers |
| Emergency | Emergency Board, Register Arrival, Visits and Report, Triage Scale |
| Nursing | Ward Nursing, Early Warning, Medicine Round, Diets and Kitchen List, Warning Scales |
| Specialist Services | Specialist Services |
| Bed Flow | Reservations and History, Free Beds Ahead |
| Microbiology | Resistance, Organisms and Antibiotics |
| Imaging Worklist | Imaging Worklist |
| Theatre Records | Theatre Records |
| Infection and Quality | Infection Control, Quality Indicators |
| Appointments | All Appointments, Calendar, Schedule New, Waiting List, Free Times |
| OPD | OPD Visits, New OPD Visit |
| IPD | Admissions, New Admission, Discharge Reports |
| Pharmacy | Prescriptions, Medicines, Controlled Medicines |
| Pathology | Lab Tests, Results, Specimen Tracking |
| Radiology | Tests, Results |
| Blood Bank | Inventory, Bags, Groups and Cross-match, Issue Blood, Transfusions |
| Ambulance | Vehicles, Dispatch Log, New Dispatch |
| Operation Theatre | OT Schedule, Add OT Case, Theatre Availability, Theatres |
| Staff Roster | Roster, My Shifts |
| Purchasing | Requests and Orders, Expiry Dates |
| Referral | Referrals, Create Referral |
| Patients | Patient List |
| Birth / Death | Birth Records, Death Records, New Birth, New Death |
| Human Resource | Attendance, Leave |
| Certificates | Overview, Birth Certificate, Death Certificate |
| Reports | Reports Workspace, Report Details, R50 - Discharge Summary Report |
| TPA Management | Providers, Claims, New Claim |
| Inventory | Items, Transactions, Low Stock, Record Consumption, Consumption Report |
| Messaging | Inbox, Sent, Compose |
| Download Center | Files |
| Live Consultation | Sessions, Schedule |
| Bed Management | Bed Overview |
| Quality & Compliance | Report Incident, Incidents, Corrective Actions, Controlled Documents, Training Records, Equipment Register |
| System Management | Report List, Download Report, Theme Management |

## Not possible with this role

- Laboratory results are signed off by the pathologist, imaging reports by the radiologist.
- You cannot validate an alert rule that you wrote yourself.
- Signed notes cannot be deleted, only corrected with a new version.

## Rules to remember

- No alert does not mean that an order is safe. The system knows only the allergies and rules that were entered.
- Sign your notes on the same day.
- Open a confidential chart only when you treat the patient.

## Questions

**Where are medicines to take home?**

Under **Pharmacy > Prescriptions**. Medicines for the ward are orders on the chart.

**Can I see my shifts?**

Yes, under **Staff Roster > My Shifts**.
