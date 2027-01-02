# Laboratory guide

[All guides](INDEX.md)

You collect and receive samples, run controls, enter results and sign them off.

## Your first day

1. Sign in and open **Pathology > Specimen Tracking**.
2. Open **Laboratory Quality > Quality Control and Import** and look at the last controls.

## Your work, step by step

### Receive a sample

1. Open **Pathology > Specimen Tracking**.
2. Scan or type the number of the label.
3. Confirm each step: collected, in transit, received. A bad sample is rejected with a reason.

![Specimen tracking](../screenshots/laboratory-samples.png)

*Specimen tracking. Page `/Lab/Samples`, signed in as Lab Technician.*

More: [Laboratory (pathology)](module-laboratory.md)

### Run the daily control

1. Open **Laboratory Quality** and choose the test.
2. Enter level, lot, target value, standard deviation and the measured value.
3. If it is rejected, correct the cause and write down what you did.

![Quality control and analyser import](../screenshots/laboratory-quality-control.png)

*Quality control and analyser import. Page `/LabQuality`, signed in as Lab Technician.*

More: [Laboratory (pathology)](module-laboratory.md)

### Enter a result

1. Open **Pathology > Results** and the request.
2. Click **Edit Result**, enter value and comment and save.
3. A value outside the approved critical limits alerts the doctor. Call as well.

![Laboratory results](../screenshots/laboratory-results.png)

*Laboratory results. Page `/Lab/Results`, signed in as Lab Technician.*

More: [Laboratory (pathology)](module-laboratory.md), [Orders, results and clinical alerts](module-orders-results.md)

### Sign off (pathologist)

1. Open the result and check it.
2. Enter your own password and click **Sign off result**. It is now locked.
3. To correct it later, revoke the sign-off with a reason.

![A laboratory result](../screenshots/laboratory-result-details.png)

*A laboratory result. Page `/Lab/ResultDetails/{id}`, signed in as Pathologist.*

More: [Laboratory (pathology)](module-laboratory.md)

### Look after the analysers

1. Open **Laboratory Quality > Analysers** and click **Messages that need attention**.
2. Open a message. It names the reason, such as an unknown sample or code.
3. Correct the cause and click **Try again now**. Results still need the usual check and sign-off.

![Messages of the analysers](../screenshots/laboratory-analyser-messages.png)

*Messages of the analysers. Page `/LabDevices/Messages`, signed in as Lab Technician.*

More: [Laboratory (pathology)](module-laboratory.md)

## Your menu

These pages are open to Lab Technician / Pathologist. Fewer pages appear when a module is switched off.

| Menu | Pages |
|---|---|
| (top level) | Dashboard, Notifications |
| Patient Charts | Charts, Care Decisions, Growth Charts, Orders, Results to Review |
| Microbiology | Cultures, Resistance, Organisms and Antibiotics |
| Laboratory Quality | Quality Control and Import, Analysers |
| Infection and Quality | Infection Control |
| Pathology | Lab Tests, Results, Specimen Tracking |
| Blood Bank | Inventory, Bags, Groups and Cross-match, Issue Blood, Transfusions |
| Ambulance | Vehicles, Dispatch Log, New Dispatch |
| Staff Roster | Roster, My Shifts |
| Purchasing | Requests and Orders, Expiry Dates |
| Patients | Patient List, Add Patient |
| Birth / Death | Birth Records, Death Records, New Birth, New Death |
| Certificates | Overview, Birth Certificate, Death Certificate |
| Reports | Report Details |
| Inventory | Items, Transactions, Low Stock, Record Consumption, Consumption Report |
| Messaging | Inbox, Sent, Compose |
| Download Center | Files |
| Bed Management | Bed Overview |
| Quality & Compliance | Report Incident, Incidents, Corrective Actions, Controlled Documents, Training Records, Equipment Register |
| System Management | Report List, Download Report, Theme Management |

## Not possible with this role

- Only a pathologist can sign off.
- Critical limits apply only after a doctor has validated them.
- A result from an analyser is never released by itself.

## Rules to remember

- Label the tube at the patient, not later.
- Never import results after a rejected control.

## Questions

**The file was refused.**

It must be CSV with the columns accession, value and comment.

**The label cannot be read.**

Type the number. If it is unclear, ask for a new sample.
