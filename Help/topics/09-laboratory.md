# Laboratory (Pathology)

## How do I request a lab test?
> url: /Lab/OrderTest | keywords: create laboratory request, lab request, order test, blood test, pathology request, laboratory order
Doctors and nurses: open **Patient Charts > Orders**, click **New order** and choose Laboratory. The test is then linked to the patient's chart, and the result comes back to the doctor for review.

In the laboratory:
1. Open **Pathology > Lab Tests** and click **Order Test**.
2. Choose the patient and the test.
3. Click **Place Order**.

## How do I collect and receive a sample?
> url: /Lab/Samples | keywords: specimen, sample collection, barcode, label, accession number, reject sample
1. Open **Pathology > Specimen Tracking**.
2. Click **Print label** and stick the label on the tube.
3. After taking the sample, choose the sample type and click **Collected**.
4. When it arrives in the laboratory, scan or type the accession number and mark it as received.

A sample that cannot be used is rejected with a reason, and a new one must be collected.

## How do I enter a lab result?
> url: /Lab/EditResult | open: /Lab/Results | keywords: result entry, enter result, lab value, complete result
1. Open **Pathology > Results** and open the result.
2. Click **Edit Result** and enter the result value and interpretation.
3. Set the status to Completed and click **Save**.

Values outside the limits your hospital has approved raise a critical alert for the doctor.

## How do I sign off a lab result?
> url: /Lab/ResultDetails | open: /Lab/Results | keywords: authorise result, release result, signature, pathologist, validate result, locked result, release report, approve result
A pathologist opens the result under **Pathology > Results**, ticks the confirmation, enters their password and clicks **Sign off result**. The result is then locked. To correct it, the pathologist first revokes the sign-off with a reason.

## How do I enter a culture?
> url: /Microbiology/Culture | open: /Microbiology | keywords: culture, microbiology, growth, organism, isolate, bacteria, antibiogram, blood culture, wound swab, no growth
1. Open **Microbiology > Cultures** and open the received sample.
2. Choose the growth, add site, microscopy or a comment, and click **Save**.
3. Click **Add an organism**, choose it and enter S, I or R for each antibiotic that was tested. Click **Save the organism**.
4. Click **Give out a preliminary report** or **Give out the final report**. The ward sees nothing before that.

"Laboratory only" keeps a line off the report. That is not possible for a resistant one. The pathologist signs the final report.

## How do I correct a culture report?
> url: /Microbiology/Culture | open: /Microbiology | keywords: corrected culture, wrong organism, wrong antibiogram, reopen culture
1. If the report is signed, the pathologist revokes the signature first.
2. Open the culture, write the reason and click **Open again**.
3. Correct the entry, write in the comment what was corrected, and give out the final report again.

The earlier report stays readable.

## How do I read a culture report?
> url: /Microbiology/Report | open: /Results | keywords: read culture, antibiogram meaning, sensitive intermediate resistant, s i r, which antibiotic is resistant
Open **Culture report** at the result, in the chart or at the order. S means sensitive, I intermediate and R resistant; the report names the standard of your laboratory. When a medicine of the patient is resistant, the doctor gets a critical alert, and a new order of it needs a reason. The report does not recommend a treatment.

## How do I see resistance over a period?
> url: /Microbiology/Resistance | keywords: resistance overview, resistance statistics, cumulative antibiogram, resistance rate
Open **Microbiology > Resistance**, choose dates and material and click **Show**. Only the first organism of each patient is counted, unless you choose all. "Few tests" marks a percentage that says little. **Download as CSV** saves the table.

## How do I maintain organisms and antibiotics?
> url: /Microbiology/Lists | keywords: list of organisms, list of antibiotics, link antibiotic to medicine, alert rule, alert organism, microbiology standard
Open **Microbiology > Organisms and Antibiotics**. The laboratory adds entries and the pathologist enters the standard. A pharmacist or pathologist clicks **Link a medicine** at an antibiotic; without a link there is no warning about resistance. An alert rule must be approved by a doctor or pathologist who did not write it.

## How do I add a lab test to the catalogue?
> url: /Lab/CreateTest | open: /Lab | keywords: new test, test catalog, normal range, test price
Open **Pathology > Lab Tests** and click **New Test**. Enter name, code, category, price and preparation time, and the unit and normal range. Click **Create Test**.

A test that has been ordered for a patient is never deleted, because all its results would go with it. **Delete** then switches it off: nobody can order it any more, and the results stay. The same applies to imaging tests.

## How do I record laboratory quality control?
> url: /LabQuality | keywords: quality control, qc, control run, westgard, target mean, standard deviation
1. Open **Laboratory Quality > Quality Control and Import**.
2. Choose the test, level and lot, and enter target mean, standard deviation and the measured value.
3. Click **Save run**. If the control is rejected you must enter the corrective action.

While the last control of a test is rejected, results of that test cannot be imported from an analyser.

## How do I import results from an analyser?
> url: /LabQuality | keywords: csv import, machine results, lis, result file
Connected analysers send their results by themselves: see **Laboratory Quality > Analysers**. For other machines:
1. Export the results from the analyser as a CSV file with the columns accession, value and comment.
2. Open **Laboratory Quality > Quality Control and Import**, choose the file and click **Import**.
3. The page lists each line that was imported or not, with the reason.

Imported results still have to be checked and signed off.

## Where can I see laboratory results and reports?
> url: /Lab/Results | keywords: view laboratory reports, lab report, lab results list, completed tests, test report, find a result
Open **Pathology > Results**. **Ordered**, **In Progress** and **Completed** show the tests by state. Open a line to see the result and to print its label. Doctors find the results that wait for their review under **Patient Charts > Results to Review**, and all results of one patient in the patient's chart.
