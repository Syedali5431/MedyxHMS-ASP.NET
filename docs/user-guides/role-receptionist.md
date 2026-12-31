# Receptionist guide

[All guides](INDEX.md)

You register patients, book appointments, receive emergency arrivals and take payments.

## Your first day

1. Sign in and open **Patients > Patient List**.
2. Practise the search: name, phone number or patient ID.
3. Open the **Calendar** of the appointments.

## Your work, step by step

### Register a patient

1. Search first. Two records for one person are dangerous.
2. Open **Patients > Add Patient** and fill in the required fields.
3. Ask for allergies and enter them.
4. Click **Create Patient**.

![Registering a patient](../screenshots/patient-registration-form.png)

*Registering a patient. Page `/Patient/Create`, signed in as Receptionist.*

More: [Patients and registration](module-patients.md)

### Book an appointment

1. Open **Appointments > Schedule New** and find the patient.
2. Choose doctor, date and time and click **Schedule Appointment**.
3. If the doctor is busy, choose another time.

![Booking an appointment](../screenshots/appointment-creation.png)

*Booking an appointment. Page `/Appointment/Create`, signed in as Receptionist.*

More: [Appointments](module-appointments.md)

### Register an emergency arrival

1. Open **Emergency > Register Arrival**.
2. Find the patient, or use the part for an unknown patient.
3. Click **Register arrival** and call a nurse at once.

![Registering an arrival](../screenshots/emergency-registration.png)

*Registering an arrival. Page `/Emergency/Register`, signed in as Receptionist.*

More: [Emergency department](module-emergency.md)

### Take a payment

1. Open **Billing > Bills** and open the bill.
2. Click **Pay Bill**, enter amount and method and save.
3. Print the receipt.

![A bill with items and payments](../screenshots/billing-details.png)

*A bill with items and payments. Page `/Billing/Details/{id}`, signed in as Accountant.*

More: [Billing and finance](module-billing.md)

### Record visitors and complaints

1. Open **Front Office** and choose **Visitors** or **Complaints**.
2. Add the entry and save.

![Front office](../screenshots/front-office.png)

*Front office. Page `/FrontOffice`, signed in as Receptionist.*

More: [Reports, messages and files](module-reports.md)

## Your menu

These pages are open to Receptionist. Fewer pages appear when a module is switched off.

| Menu | Pages |
|---|---|
| (top level) | Dashboard, Notifications |
| Patient Portal | Patient Messages, Parents and Carers |
| Emergency | Emergency Board, Register Arrival |
| Bed Flow | Reservations and History, Free Beds Ahead |
| Appointments | All Appointments, Calendar, Schedule New, Waiting List, Free Times |
| Ambulance | Vehicles, Dispatch Log, New Dispatch |
| Staff Roster | Roster, My Shifts |
| Purchasing | Requests and Orders, Expiry Dates |
| Insurance Claims | Claims, Files for Insurers |
| Billing | Bills, New Bill |
| Front Office | Overview, Visitors, Complaints |
| Patients | Patient List, Add Patient |
| Birth / Death | Birth Records, Death Records, New Birth, New Death |
| Certificates | Overview, Birth Certificate, Death Certificate |
| Reports | Report Details |
| TPA Management | Providers, Claims, New Claim |
| Inventory | Items, Transactions, Low Stock, Record Consumption, Consumption Report |
| Messaging | Inbox, Sent, Compose |
| Download Center | Files |
| Live Consultation | Sessions, Schedule |
| Bed Management | Bed Overview |
| Quality & Compliance | Report Incident, Incidents, Corrective Actions, Controlled Documents, Training Records, Equipment Register |
| System Management | Report List, Download Report, Theme Management |

## Not possible with this role

- You do not see the clinical chart, orders or results.
- You cannot change beds, only look.
- You cannot add insurers; ask an administrator.

## Rules to remember

- Compare name and date of birth with an identity document.
- Do not read personal details aloud at the desk.
- Turn the screen away from visitors.

## Questions

**Where do I enter the insurance?**

Open the patient and click **Insurance**.

**A patient forgot the portal password.**

An administrator sets a new one under **Password Mgmt**.
