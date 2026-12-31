# Inpatients, beds and discharge

## How do I admit a patient?
> url: /IPD/Create | keywords: admission, admit, inpatient, ipd, ward, new admission, hospitalise
1. Open **IPD > New Admission**.
2. Choose the patient, the doctor and the admission type.
3. Choose the ward. The list of beds then shows the free beds of that ward. Choose the bed.
4. Enter daily charges and diagnosis. Treatment and notes are optional.
5. Click **Create Admission**.

The bed is then shown as occupied. A patient can have one open admission at a time. To admit someone from the emergency department, use **Admit** on the emergency visit.

## How do I discharge a patient?
> url: /Discharge/Patient | open: /IPD | keywords: discharge, release patient, send home, goes home, going home, leave hospital, discharge summary
1. Open **IPD > Admissions** and find the patient.
2. Click **Discharge Patient**.
3. Enter the discharge date and time, the condition at discharge and the final diagnosis. These are required.
4. If the line about the medicines says that they are not decided yet, click **Decide now** first. Then add the course in hospital, remarks on medicines, advice and follow-up.
5. Click **Discharge and save draft** if the report needs more work, or **Discharge and complete report** when it is finished.

The bed is freed and set to Cleaning, the IPD bill is completed and open hospital medicine orders end. A completed report is locked. Only an administrator can reopen it.

## Where do I find a discharge report?
> url: /Discharge | keywords: discharge summary, print discharge, pdf, report, reopen
Open **IPD > Discharge Reports**. Filter by patient, dates or status and click **Show reports**. Use **View** to read and print it, or **Download PDF**. Drafts have a **Complete** button.

## How do I see which beds are free?
> url: /BedManagement | keywords: free bed, available bed, bed status, occupancy, bed overview, vacant
Open **Bed Management > Bed Overview**. Every bed shows its status: available, occupied, reserved, cleaning or maintenance. Filter by block, floor, ward or room number.

## How do I move a patient to another bed?
> url: /BedManagement | keywords: transfer bed, change bed, move patient, change ward, change room, another ward
1. Open **Bed Management > Bed Overview** and find the patient's bed.
2. Choose **Transfer**.
3. Choose the target bed. Only available beds are offered. A bed that needs an administrator's approval, such as intensive care, can be chosen only by an administrator.
4. Click **Transfer**.

## How do I reserve a bed?
> url: /BedFlow | keywords: reservation, hold bed, book bed, keep bed
1. Open **Bed Flow > Reservations and History** and open **Reserve a bed**.
2. Find the patient and choose the bed.
3. Enter until when the bed is kept and the reason, then click **Reserve**.

The reserved bed can only be given to that patient. The same page shows the history of every bed. A reservation ends by itself when its time is over.

## How do I add beds or wards?
> url: /BedManagement/Create | keywords: new bed, new ward, add bed, create ward, room, additional beds, new ward
1. For a new ward: open **Bed Management > Bed Overview**, click **Wards**, then **Add Ward**.
2. For beds: open **Bed Management > Add Bed**, choose the ward, enter block, floor, room number, how many beds, type and daily charges, and click **Create Beds**.

## A bed stays on Cleaning. How do I free it?
> url: /BedManagement | keywords: cleaning, bed blocked, maintenance, make bed available, bed status
Open **Bed Management > Bed Overview**, open the menu of the bed and set it to Available once it is clean. An occupied bed cannot be changed this way: discharge or transfer the patient first.

## How do I see how many beds will be free?
> url: /BedFlow/Forecast | open: Bed Flow > Free Beds Ahead | keywords: free beds tomorrow, bed forecast, expected free beds, bed planning, beds next week, occupancy forecast
1. Open **Bed Flow > Free Beds Ahead**. The table shows the free beds of every ward for the evening of each day.
2. Choose 7, 14 or 28 days.

The numbers come only from what was entered: beds that can be used, expected days, planned admissions and reservations for today. A patient without an expected day, or whose day has passed, counts as staying. A red field means that more patients are planned than there are beds.

## How do I enter the expected day of discharge?
> url: /BedFlow/Forecast | open: Bed Flow > Free Beds Ahead | for: Doctor, Nurse | keywords: expected discharge, discharge date planned, going home, when does patient leave, waits for transport
1. Open the admission, or **Bed Flow > Free Beds Ahead** and the row of the patient.
2. Enter the day, and what the discharge waits for, for example transport.
3. Click **Save**. A new day replaces the old one.

This does not discharge the patient.

## How do I plan an admission?
> url: /BedFlow/Forecast | open: Bed Flow > Free Beds Ahead | for: Doctor, Nurse | keywords: planned admission, elective admission, admission next week, book admission
1. Open **Bed Flow > Free Beds Ahead**.
2. Choose the patient and the ward, enter the day, the nights and the reason, and click **Plan**.
3. When the patient has come and is admitted, click **Arrived**. If the patient does not come, click **Cancel** and enter the reason.

A plan keeps no bed. On the day itself reserve a bed under **Reservations and History**.
