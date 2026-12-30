# Appointments and outpatients

## How do I book an appointment?
> url: /Appointment/Create | keywords: schedule appointment, new appointment, make appointment, booking, doctor visit
1. Open **Appointments > Schedule New**.
2. Type the patient's name or ID and click **Search**, then choose the patient.
3. Choose the doctor, the appointment type, the date and the time.
4. Add symptoms or notes if needed and click **Schedule Appointment**.

## How do I reschedule or cancel an appointment?
> url: /Appointment/UpdateStatus | open: /Appointment | keywords: change appointment, move appointment, cancel booking, no show, appointment status, completed
1. Open **Appointments > All Appointments** and find the appointment.
2. To change doctor, date or time click **Edit Appointment**, then **Update Appointment**.
3. To cancel it, or mark it as confirmed or completed, click **Update Status**, choose the new status and click **Update Status** again.

## How do I see the appointments of a day?
> url: /Appointment/Calendar | keywords: calendar, today's appointments, day view, week, doctor schedule, filter
Open **Appointments > Calendar** and choose day, week or month. Use **Doctor Filter** and **Status Filter** to narrow it. **All Appointments** shows the same as a list, which you can filter and export.

## How do I print an appointment slip?
> url: /Appointment/Details | open: /Appointment | keywords: slip, token, print appointment, paper with the appointment time
Open the appointment with **View Details** and click **Print Slip**.

## How do I record an outpatient (OPD) visit?
> url: /OPD/Create | keywords: opd visit, outpatient, consultation, clinic visit, new visit, consultation fee
1. Open **OPD > New OPD Visit**.
2. Choose the patient and the doctor, and enter visit date, consultation fee and symptoms.
3. Add diagnosis, treatment and prescription if they are known already.
4. Choose the payment status and click **Create Visit**. **Pending** makes an open bill. Choose **Paid** only when you have received the money: it is booked on the bill as cash. **Waived** makes no bill.

## How do I change or print an OPD visit?
> url: /OPD | keywords: edit opd, diagnosis opd, opd slip, print visit, update visit
Open **OPD > OPD Visits** and find the visit. **Edit** changes diagnosis, treatment, prescription, notes and payment status. If the visit has a bill, its payment status follows the bill: record the payment on the bill and the visit shows **Paid**. **View Details** has the **Print Slip** button. A visit with a diagnosis, treatment or notes can only be deleted by an administrator.

## How do I refer a patient to another doctor or hospital?
> url: /Referral/Create | keywords: referral, refer, external, transfer to specialist
1. Open **Referral > Create Referral**.
2. Choose the patient and enter who the patient is referred to, the date and the reason.
3. Add the insurance provider and policy if it applies.
4. Click **Save Referral**.

## How do I hold an online consultation (telemedicine)?
> url: /LiveConsultation/Schedule | keywords: video call, video consultation, telemedicine, online, live consultation, zoom, meeting link, remote, teleconsultation, plan
1. Open **Live Consultation > Schedule**.
2. Choose the patient, the doctor, the date and time and the duration.
3. Leave the platform on **Built in** to use the video room of MedyxHMS. For another service choose it and enter the **Meeting link**.
4. Click **Plan consultation**. The patient sees the visit in the portal under **Video Visits** and agrees to it there.
5. At the time of the visit open the consultation and click **Open the room**. The patient waits until you click **Let the patient in**.
6. Click **Finish**, write the summary and click **Finish and save**.

The room opens only a short time before the visit. The call is not recorded.

## Why does my camera or microphone not work in the video room?
> url: /LiveConsultation | keywords: camera, microphone, no sound, no picture, video problem, black screen, cannot hear, connection lost
1. Allow the camera and the microphone when the browser asks. If you refused before, change it at the lock symbol next to the address.
2. Close other programs that use the camera.
3. Check that the address starts with https. Browsers block the camera on other addresses.
4. Click **Connect again** in the room.

If both people see the room but no picture arrives, the network needs a TURN server. An administrator sets it up under **Connections > Video consultations**.

## How do I put a patient on the waiting list?
> url: /WaitingList/Create | open: Appointments > Waiting List | keywords: waiting list, queue for appointment, no free time, doctor is full, wait for appointment, add to waiting list, urgency
1. Open **Appointments > Waiting List** and click **Add a patient**. On the page of a patient the button is **Add to the waiting list**.
2. Choose the patient, the department and, if the patient wants one doctor only, the doctor.
3. Enter the reason and the urgency that the doctor has given: **Urgent**, **Soon** or **Routine**. Enter the **Latest day** if the doctor named one.
4. Write down when the patient can come, and tick **Can come at short notice** if that is so.
5. Click **Add to the list**.

The order is: urgency, then patients whose latest day has passed, then the longest wait. The program does not judge how urgent somebody is. A change of the urgency or the latest day needs a reason.

## How do I offer a free time to the next patient on the waiting list?
> url: /WaitingList/Free | open: Appointments > Free Times | keywords: free time, cancelled appointment, free slot, fill gap, offer appointment, next patient, somebody cancelled, short notice
1. Open **Appointments > Free Times**. Times of cancelled appointments are listed there. For another time choose the doctor, the date and the time and click **Who is next?**. A cancelled appointment has the button **Offer This Time to the Waiting List**.
2. The patient marked **Next** fits best. Check **Answer until** and click **Offer the time**. For another patient you must write why.
3. The message says whether the patient was told by SMS or whether you must call.
4. When the patient answers on the phone, open the entry and click **Accepts: book it** or **Declines**. Patients with a portal account can answer there.

The time is kept until the answer is due, and nobody else can book it. Without an answer it is free again and reception gets a notice. A patient who declines keeps the place on the list. A time in less than two days is offered first to patients who can come at short notice.

## How does a patient get SMS reminders about appointments?
> url: /WaitingList | open: Patients > a patient | keywords: sms, text message, reminder, remind patient, agree, consent sms, no sms, mobile number, stop sms
1. Ask the patient. Other people who see the phone can read the message.
2. Open the patient and click **Patient agrees** or **Patient does not want it** at **SMS about appointments**. The choice is also on the entry of the waiting list, and patients can set it in the portal.

A patient who agreed gets one SMS on the day before the appointment, between 8:00 and 20:00, and one when a free time is offered. The text names the hospital, the date and the time, not the doctor or the reason. Without an answer from the patient no SMS is sent. Answers to an SMS are not read.

An administrator must have switched the messages on. The entry of the waiting list says why a patient gets no SMS.
