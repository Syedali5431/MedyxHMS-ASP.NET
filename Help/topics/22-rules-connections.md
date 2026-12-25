# Alert rules, medicine reference and connections

## Why is there no interaction alert for two medicines?
> url: /DecisionSupport/Rules | keywords: no alert, missing alert, no warning, interaction not shown, allergy alert missing, drug interaction check
An alert appears only when your hospital has an approved rule or a medicine reference in use, and when the medicines are linked to it. No alert does not mean that a combination is safe. Check with a pharmacist, and tell the person responsible for the **Alert Rules**.

## How do I import a medicine reference?
> url: /MedicineReference | keywords: drug database, medicine reference, formulary import, interaction database, reference edition, licence of medicine data
1. Open **Patient Charts > Medicine Reference** and choose the **Reference file** under **Import an edition**.
2. Confirm that the hospital holds a licence for the data and click **Import**.
3. A doctor or pharmacist who did not import it checks the content and clicks **Approve**, then **Put in use**.
4. Click **Link medicines** and confirm which entry belongs to which medicine of the hospital.

## How do I verify an allergy?
> url: /ClinicalChart | keywords: verify allergy, confirm allergy, refute allergy, unverified allergy, allergy status, wrong allergy
1. Open the patient under **Patient Charts > Charts** and find the allergy.
2. Click **More**, choose **Verified** or **Refuted**, enter what it is based on and click **Verify**.

Doctors and pharmacists can verify. To remove a wrong allergy choose **Entered in error** and give a reason: it stays in the history.

## How do I connect a laboratory analyser?
> url: /LabDevices | keywords: analyser, analyzer, lab machine, instrument, hl7, astm, connect device, interface, add an analyser
1. Open **Laboratory Quality > Analysers** and fill in **Add an analyser**: name, message format, connection. Click **Save analyser**.
2. Open the analyser and link each code to one of our tests under **Codes and tests**, with the unit the analyser sends.
3. Send a sample as a test and check the result under **Messages**.

Results from an analyser still need the usual check and release.

## An analyser result did not arrive. What can I do?
> url: /LabDevices/Messages | keywords: result missing from analyser, analyser message, unknown code, unknown sample, message needs attention, machine result, machine measured, not in the system
1. Open **Laboratory Quality > Analysers** and click **Messages that need attention**.
2. Open the message. It shows the reason: for example an unknown sample number, a code without a test, or another unit.
3. Correct the cause and click **Try again now**. Use **Dismiss** only when the message is not needed.

If there is no message at all, check the connection of the analyser.

## How do I set up the image archive (PACS)?
> url: /Integrations/Pacs | keywords: pacs address, dicomweb, image archive, viewer address, connect pacs
Open **Connections** and then the image archive. Tick **Connected**, enter the **DICOMweb address**, the **Viewer address** and the sign-in, and click **Save**. **Test the connection** shows whether the archive answers.

## How do I give another program access with FHIR?
> url: /Integrations/Fhir | keywords: fhir, api, external program, interface, integration, third party access, share data with another system
1. Open **Connections > FHIR**.
2. Enter the name of the program, the hospital, how long the access is valid, the purpose and the responsible person.
3. Tick only the data the program needs and click **Create access**.
4. Copy the secret at once: it is shown only one time.

**Switch off** ends an access immediately. Every request of a program is recorded.

## How do I register an app that doctors and nurses open themselves?
> url: /Integrations/Fhir | keywords: app launch, connected app, register app, redirect uri, return address, launch url, oauth, app for doctors
1. Open **Connections > FHIR** and enter name, hospital, end date and purpose of the app.
2. Under **Who signs in?** choose one of the two answers with a doctor or nurse. The supplier of the app knows whether it can keep a secret.
3. Enter the **return addresses** exactly as the supplier gives them, and the **start address** if the app is to be opened from the patient chart.
4. Tick only the data the app needs and click **Create access**.

The app reads one patient at a time, only after a doctor or nurse allows it, and for one hour at most.

## How do I set up video consultations?
> url: /Integrations/Telemedicine | keywords: turn server, stun, video settings, room opens before, telemedicine settings
Open **Connections > Video consultations**. Enter how many minutes before and after the visit the room is open, and the **TURN server** with its secret if people connect from outside the hospital's network. Click **Save**.
