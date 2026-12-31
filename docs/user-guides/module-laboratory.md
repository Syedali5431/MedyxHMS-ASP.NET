# Laboratory (pathology)

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Test catalogue, requests, samples with labels, results, sign-off, quality control and analyser import.

## 2. Purpose

From the tube to a signed result, without mixing up samples.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Lab Test Catalog | Pathology > Lab Tests | SuperAdmin, Admin, Doctor, Lab Technician, Pathologist |
| Specimen Tracking | Pathology > Specimen Tracking | SuperAdmin, Admin, Doctor, Lab Technician, Pathologist |
| Lab Results | Pathology > Results | SuperAdmin, Admin, Doctor, Lab Technician, Pathologist |
| Laboratory Quality Control | Laboratory Quality > Quality Control and Import | SuperAdmin, Admin, Lab Technician, Pathologist |
| Laboratory Analysers | Laboratory Quality > Analysers | SuperAdmin, Admin, Lab Technician, Pathologist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Signing off a result: pathologists only, with their own password.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Pathology**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Lab Tests** is the catalogue.
- **Specimen Tracking** shows each sample and where it is.
- **Results** lists requests by status.
- **Quality Control and Import** shows control runs and the analyser import.
- **Analysers** lists connected devices, their tests and every message they sent.

## 7. Step by step

### How do I request a lab test?

Doctors and nurses: open **Patient Charts > Orders**, click **New order** and choose Laboratory. The test is then linked to the patient's chart, and the result comes back to the doctor for review.

In the laboratory:
1. Open **Pathology > Lab Tests** and click **Order Test**.
2. Choose the patient and the test.
3. Click **Place Order**.

### How do I collect and receive a sample?

1. Open **Pathology > Specimen Tracking**.
2. Click **Print label** and stick the label on the tube.
3. After taking the sample, choose the sample type and click **Collected**.
4. When it arrives in the laboratory, scan or type the accession number and mark it as received.

A sample that cannot be used is rejected with a reason, and a new one must be collected.

### How do I enter a lab result?

1. Open **Pathology > Results** and open the result.
2. Click **Edit Result** and enter the result value and interpretation.
3. Set the status to Completed and click **Save**.

Values outside the limits your hospital has approved raise a critical alert for the doctor.

### How do I sign off a lab result?

A pathologist opens the result under **Pathology > Results**, ticks the confirmation, enters their password and clicks **Sign off result**. The result is then locked. To correct it, the pathologist first revokes the sign-off with a reason.

### How do I enter a culture?

1. Open **Microbiology > Cultures** and open the received sample.
2. Choose the growth, add site, microscopy or a comment, and click **Save**.
3. Click **Add an organism**, choose it and enter S, I or R for each antibiotic that was tested. Click **Save the organism**.
4. Click **Give out a preliminary report** or **Give out the final report**. The ward sees nothing before that.

"Laboratory only" keeps a line off the report. That is not possible for a resistant one. The pathologist signs the final report.

### How do I correct a culture report?

1. If the report is signed, the pathologist revokes the signature first.
2. Open the culture, write the reason and click **Open again**.
3. Correct the entry, write in the comment what was corrected, and give out the final report again.

The earlier report stays readable.

### How do I read a culture report?

Open **Culture report** at the result, in the chart or at the order. S means sensitive, I intermediate and R resistant; the report names the standard of your laboratory. When a medicine of the patient is resistant, the doctor gets a critical alert, and a new order of it needs a reason. The report does not recommend a treatment.

### How do I see resistance over a period?

Open **Microbiology > Resistance**, choose dates and material and click **Show**. Only the first organism of each patient is counted, unless you choose all. "Few tests" marks a percentage that says little. **Download as CSV** saves the table.

### How do I maintain organisms and antibiotics?

Open **Microbiology > Organisms and Antibiotics**. The laboratory adds entries and the pathologist enters the standard. A pharmacist or pathologist clicks **Link a medicine** at an antibiotic; without a link there is no warning about resistance. An alert rule must be approved by a doctor or pathologist who did not write it.

### How do I add a lab test to the catalogue?

Open **Pathology > Lab Tests** and click **New Test**. Enter name, code, category, price and preparation time, and the unit and normal range. Click **Create Test**.

A test that has been ordered for a patient is never deleted, because all its results would go with it. **Delete** then switches it off: nobody can order it any more, and the results stay. The same applies to imaging tests.

### How do I record laboratory quality control?

1. Open **Laboratory Quality > Quality Control and Import**.
2. Choose the test, level and lot, and enter target mean, standard deviation and the measured value.
3. Click **Save run**. If the control is rejected you must enter the corrective action.

While the last control of a test is rejected, results of that test cannot be imported from an analyser.

### How do I import results from an analyser?

Connected analysers send their results by themselves: see **Laboratory Quality > Analysers**. For other machines:
1. Export the results from the analyser as a CSV file with the columns accession, value and comment.
2. Open **Laboratory Quality > Quality Control and Import**, choose the file and click **Import**.
3. The page lists each line that was imported or not, with the reason.

Imported results still have to be checked and signed off.

### Where can I see laboratory results and reports?

Open **Pathology > Results**. **Ordered**, **In Progress** and **Completed** show the tests by state. Open a line to see the result and to print its label. Doctors find the results that wait for their review under **Patient Charts > Results to Review**, and all results of one patient in the patient's chart.

### How do I connect a laboratory analyser?

1. Open **Laboratory Quality > Analysers** and fill in **Add an analyser**: name, message format, connection. Click **Save analyser**.
2. Open the analyser and link each code to one of our tests under **Codes and tests**, with the unit the analyser sends.
3. Send a sample as a test and check the result under **Messages**.

Results from an analyser still need the usual check and release.

### An analyser result did not arrive. What can I do?

1. Open **Laboratory Quality > Analysers** and click **Messages that need attention**.
2. Open the message. It shows the reason: for example an unknown sample number, a code without a test, or another unit.
3. Correct the cause and click **Try again now**. Use **Dismiss** only when the message is not needed.

If there is no message at all, check the connection of the analyser.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **New Test** | Lab Test Catalog | Opens the form for a new entry, or saves it when you are already on the form. |
| **Order Test** | Lab Test Catalog | Opens the form for a new entry, or saves it when you are already on the form. |
| **View Results** | Lab Test Catalog | Opens the entry. |
| **Search** | Lab Test Catalog | Shows only the rows that match your choice. Nothing is changed. |
| **Clear** | Lab Test Catalog | Removes the filters and shows everything again. |
| **Edit** | Lab Test Catalog | Opens the entry so that you can change it, or saves the change. |
| **Delete** | Lab Test Catalog | **Delete** removes the record, after asking you to confirm. **Deactivate** keeps the record but closes it for use. Prefer deactivating when the record has been used. |
| **Back to Results** | Order Lab Test | Goes to the list. |
| **Cancel** | Order Lab Test | Leaves the page without saving. |
| **Print label** | Specimen Tracking | Opens a version for the printer. |
| **Completed** | Lab Results | Saves this step with your name and the time. |
| **View** | Lab Results | Opens the entry. |
| **Save** | Edit Lab Result | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Edit Result** | Lab Result Details | Opens the entry so that you can change it, or saves the change. |
| **Sign off result** | Lab Result Details | It finishes the document in your name and locks it. Later corrections need a new version, a reopening or a reason, depending on the page. |
| **Back to Tests** | Create Lab Test | Goes to the list. |
| **Create Test** | Create Lab Test | Opens the form for a new entry, or saves it when you are already on the form. |
| **Save run** | Laboratory Quality Control | Saves this step with your name and the time. |
| **Import** | Laboratory Quality Control | Sends a file to the system. |
| **Save analyser** | Laboratory Analysers | Saves this step with your name and the time. |
| **Show** | Analyser Messages | Shows only the rows that match your choice. Nothing is changed. |
| **Open** | Analyser Messages | Opens the entry. |

## 9. Important form fields

**Order Lab Test**

| Field | Required | Kind |
|---|---|---|
| Patient | Yes | text |
| Lab Test | Yes | choose from a list |
| Preparation Time | No | text |
| Normal Range | No | text |
| Order Number (Optional) | No | text |

**Create Lab Test**

| Field | Required | Kind |
|---|---|---|
| Test Name | Yes | text |
| Test Code | Yes | text |
| Category | Yes | choose from a list |
| Price (PKR) | Yes | number |
| Preparation Time (Hours) | Yes | number |
| Unit | No | text |
| Normal Range | No | text |
| Description | No | text |
| Active | No | tick box |

**Laboratory Quality Control**

| Field | Required | Kind |
|---|---|---|
| Test | Yes | choose from a list |
| Level | Yes | text |
| Lot | Yes | text |
| Target mean | Yes | number |
| Standard deviation | Yes | number |
| Measured | Yes | number |
| CSV file | Yes | file |
| Analyser | No | text |
| Corrective action | No | text |

**Laboratory Analysers**

| Field | Required | Kind |
|---|---|---|
| File in the format of this analyser | Yes | file |
| Name | Yes | text |
| Analyser | No | choose from a list |
| Manufacturer and model | No | text |
| Serial number | No | text |
| Message format | No | choose from a list |
| Sample number (HL7) | No | choose from a list |
| Connection | No | choose from a list |
| IP address | No | text |
| Our port | No | number |
| In use | No | tick box |

## 10. Example

1. The doctor's order appears under **Results** as ordered.
2. The technician prints the label, collects the sample and marks it as received.
3. The technician runs the control of the day and saves it under **Laboratory Quality**.
4. The technician enters the result. The pathologist signs it off with their password.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Catalogue of laboratory tests](../screenshots/laboratory-tests.png)

*Catalogue of laboratory tests. Page `/Lab`, signed in as Lab Technician.*

![Specimen tracking](../screenshots/laboratory-samples.png)

*Specimen tracking. Page `/Lab/Samples`, signed in as Lab Technician.*

![Laboratory results](../screenshots/laboratory-results.png)

*Laboratory results. Page `/Lab/Results`, signed in as Lab Technician.*

![A laboratory result](../screenshots/laboratory-result-details.png)

*A laboratory result. Page `/Lab/ResultDetails/{id}`, signed in as Pathologist.*

![Quality control and analyser import](../screenshots/laboratory-quality-control.png)

*Quality control and analyser import. Page `/LabQuality`, signed in as Lab Technician.*

![Connected analysers](../screenshots/laboratory-analysers.png)

*Connected analysers. Page `/LabDevices`, signed in as Lab Technician.*

![Messages of the analysers](../screenshots/laboratory-analyser-messages.png)

*Messages of the analysers. Page `/LabDevices/Messages`, signed in as Lab Technician.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "The last quality control of this test was rejected." | Correct the cause and save a good control run before importing. |
| "This result has been signed off and is locked." | It is signed off. The pathologist must revoke the sign-off with a reason. |
| Accession number not found | Read the label again. The sample may belong to another hospital. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Which files can be imported?**

CSV with the columns accession, value and comment. Analysers can also send results directly with HL7 or ASTM; an administrator sets the device up under **Analysers**.

**Is a result from an analyser final?**

No. It waits for a technician to accept it and for the sign-off, like a typed result.

> **Safety:** Critical limits apply only after a doctor has validated them. Report critical values by telephone as your laboratory policy requires.

## 15. Related modules

- [Orders, results and clinical alerts](module-orders-results.md)
- [Billing and finance](module-billing.md)
- [Quality, safety and infection control](module-quality-safety.md)
