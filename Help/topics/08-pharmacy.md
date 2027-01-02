# Pharmacy

## How do I check pharmacy stock?
> url: /Prescription/Medicines | keywords: medicine stock, enough, left, run out, stock level, low stock medicine, pharmacy inventory, quantity, available medicine, expiry date
1. Open **Pharmacy > Medicines**.
2. Search for the medicine. The list shows stock quantity, minimum level and expiry date.
3. Click the medicine for its details.

The **Expiry Medicine Report** in the Reports Workspace lists medicines that expire soon.

## How do I add a medicine or change its stock?
> url: /Prescription/CreateMedicine | open: /Prescription/Medicines | keywords: new medicine, add drug, update stock, price of medicine, batch
1. Open **Pharmacy > Medicines** and click **Add Medicine**.
2. Enter name, dosage form, unit price, stock quantity, minimum stock level and expiry date. Add generic name, strength and batch number: alerts use the generic name.
3. Click **Add Medicine**.

To change an existing medicine open it, click **Edit**, and then **Save Changes**.

## How do I create a prescription?
> url: /Prescription/Create | keywords: prescribe, prescription, dispense, pharmacy bill, medicine for patient, prescription stopped, alert on prescription, allergy prescription
1. Open **Pharmacy > Prescriptions** and click **New Prescription**.
2. Choose the pharmacy bill, or a new bill, and the patient.
3. Choose the medicine and enter dosage, frequency, duration and quantity. Write the dosage as a number and a unit, for example 500 mg or 1 tablet.
4. Click **Create Prescription**.

The program compares the medicine with the allergies, the open orders, the prescriptions whose days are not over, and the rules and dose limits of the hospital. If an alert needs a decision, nothing is saved yet. Choose another medicine or, as a doctor, enter the reason why you continue. Other people ask a doctor. All alerts and the reason stay on the page of the prescription.

**Dose not checked** means that the program could not compare the dose, for example with the frequency *As needed*. Check the dose yourself. A medicine without a dose limit is not checked either; the message after saving says so.

Doctors, general staff and administrators create prescriptions. Pharmacists open them to hand out the medicine and print the receipt.

For a patient on a ward use **Orders** instead, so that the nurses see the medicine on the medication chart.

## How do I check a medicine order as a pharmacist?
> url: /Emar | keywords: verify order, pharmacist check, medication review, pharmacy verification
Open **Nursing > Medicine Round**. Orders that no pharmacist has checked yet are listed with a **Checked** button. Compare the order with the patient's allergies and other medicines, then click **Checked**. Your name and the time are stored with the order.

## How do I record a payment for medicines?
> url: /Prescription/Details | open: /Prescription | keywords: pay pharmacy bill, medicine payment, unpaid pharmacy bill, record payment pharmacy, patient pays for medicine
1. Open **Pharmacy > Prescriptions** and open the prescription.
2. Under **Pharmacy bill** the page shows the total, what is paid and what is owed.
3. Enter the amount, choose how it was paid and click **Record payment**.

A part of the amount is possible, more than is owed is not. Pharmacists, general staff and administrators record payments. Reports show this money on the day of the bill.

## How do I print a pharmacy receipt?
> url: /Prescription/Details | open: /Prescription | keywords: pharmacy bill, receipt, print prescription
Open **Pharmacy > Prescriptions**, open the prescription and click **Pharmacy Bill Receipt**. **Print** prints the prescription itself.

## How do I write in the register of controlled medicines?
> url: /ControlledMedicines/Register | open: /ControlledMedicines | keywords: controlled medicine, controlled drugs register, narcotic register, opioid register, running balance, second person, witness, discard ampoule, send to ward, delivery of controlled medicine
1. Open **Pharmacy > Controlled Medicines**, then the place and the medicine.
2. Open what you want to do: **Delivery received**, **Give out to a patient**, **Send to a ward or another place**, **Dose that is not on the medication chart** or **Discard**.
3. Fill in the fields.
4. The second person enters their own user name and password. Click **Save**.

Each entry shows the balance after it. The pharmacy stock follows the register of the pharmacy. With the pharmacy, one of the two people must be a pharmacist. A wrong entry is never deleted: use **Correct an entry** with its number.

## How do I give a dose of a controlled medicine?
> url: /Emar/Chart | open: /Emar | keywords: give controlled medicine, controlled dose, second person for dose, witness password, nobody can sign, rest of ampoule
1. Open the medication chart of the patient and click **Record dose** or **Record as-needed dose**.
2. Under **Taken from** choose the register. The register of the patient's ward is chosen already.
3. Enter **Taken out** and, when a part was destroyed, **Of that discarded**.
4. The second person enters their own user name and password. Click **Save**.

The dose is on the chart and in the register at the same time. If nobody can sign, tick **Nobody can sign now** and write why. The pharmacist and the administrator are told and check the entry. For the patient's own supply choose **Not from a register** and write the reason.

## How do I count the controlled medicines?
> url: /ControlledMedicines/Count | open: /ControlledMedicines | keywords: count controlled medicines, shift count, change of shift, count differs, missing ampoule, difference in register, settle difference
1. Open **Pharmacy > Controlled Medicines** and click **Count now** beside the place.
2. Count together with a second person and enter every number, also 0. The page does not show the expected number.
3. The second person enters their own user name and password. Click **Save the count**.

If a number differs, the pharmacist and the administrator are told and the register stays as it is. Look first for a dose that was not written down and add it. Then a pharmacist or an administrator who did not count clicks **Settle**, counts again with a second person and writes the explanation.

## How do I mark a medicine as controlled?
> url: /ControlledMedicines/Medicines | open: /ControlledMedicines/Medicines | keywords: mark controlled, make medicine controlled, end control, add ward register, place for controlled medicines, how often to count
1. As a pharmacist or administrator open **Pharmacy > Controlled Medicines** and click **Medicines and places**.
2. Under **Mark a medicine as controlled** choose the medicine, enter what is counted (tablet, ampoule) and the stock counted now. A second person signs.
3. Under **Places** add each ward, or another place such as theatre, and choose how often it is counted.

MedyxHMS brings no list of controlled medicines: the hospital decides, following the law of its country. After that the stock on the medicine page is locked.
