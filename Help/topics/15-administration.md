# Administration and settings

## How do I change a user's permissions?
> url: /Staff | keywords: user permissions, roles, access rights, configure permissions, give access, privileges, role and permission, should not see, remove access
What a person can open depends on three things:
1. **Role.** Open **Human Resource > Staff**, click **Edit Staff** and tick the roles the person needs.
2. **Modules.** A SuperAdmin opens **Setup / Settings > User Module Access**, chooses the person and turns modules on or off for them.
3. **Hospitals.** Open **Setup / Settings > Hospitals / Branches** and click **Staff Access** to choose in which hospitals the person works.

The person has to sign in again for a new role to apply. Give people only what they need for their work.

## How do I turn a module on or off?
> url: /ModuleManagement | keywords: module management, enable module, disable module, hide module, licence module
A SuperAdmin opens **Setup / Settings > Module Management** and switches the module. A module that is off is hidden from everyone except SuperAdmins. Use **User Module Access** to switch it for one person. A module that is not in the hospital's licence cannot be used.

## How do I change the hospital settings?
> url: /Hospital | keywords: hospital settings, configure hospital, hospital name, hospital address, logo, registration number, branch settings
1. Open **Setup / Settings > Hospitals / Branches** and click **Edit** for the hospital.
2. Change name, code, address, phone, email or registration number and click **Save**.

Other settings: **Printers** (currency and receipt footer), **App Config** (public website), **Security & Backups** (two-step sign-in for administrators or all staff, backups; SuperAdmin only), **Privacy** (requests from patients, data breaches, contact for the privacy policy).

## How do I add a hospital or branch?
> url: /Hospital/Create | open: /Hospital | keywords: new hospital, add branch, second hospital
Open **Setup / Settings > Hospitals / Branches** and click **Add Hospital**. Enter name and code and click **Save**. Then give staff access with **Staff Access**. Each hospital sees only its own records.

## How do I make a backup?
> url: /SecuritySettings | keywords: backup, restore, database backup, disaster recovery, security settings, retention
A SuperAdmin opens **Setup / Settings > Security & Backups**. The page shows the backups and the settings for them. Test regularly that a backup can be restored, and keep a copy outside the server. Also back up the folder `App_Data\keys` of the program, kept apart from the database copies: without it the stored two-step keys and the passwords of mail, SMS and payment services cannot be read.

## How do I make backups automatically?
> url: /SecuritySettings/Backups | keywords: scheduled backup, automatic backup, nightly backup, backup plan, backup failed, retention
1. A SuperAdmin opens **Setup / Settings > Security & Backups** and then the page of the backups.
2. Under **Schedule** choose daily or weekly, the time and how many days a backup is kept. Enter a folder if the uploaded files must be saved too. Click **Save schedule**.

The newest three scheduled backups always stay, and backups made by hand are never deleted. When a backup fails or is missing, every SuperAdmin gets a notice. The folder `App_Data/keys` is not included: copy it separately.

## How do I set up single sign-on?
> url: /Integrations/SignOn | keywords: single sign-on, sso, openid connect, entra id, azure ad, adfs, keycloak, okta, identity provider, client secret
1. Register MedyxHMS at the identity provider of your organisation. The two addresses it needs are at the bottom of the page.
2. A SuperAdmin opens **Setup / Settings > Connections > Single sign-on**, enters the address of the provider, the client ID and the client secret, and clicks **Save** and **Test the connection**.
3. Tick **Single sign-on is on** and save again.

Each person connects the own account once. Roles and rights are given in MedyxHMS: a group of the provider only proposes a role for a new account, never an administrator role.

## How do I switch on the mobile app?
> url: /Integrations/Mobile | keywords: enable mobile app, allow phones, mobile settings, signed-in devices, sign out a user's phone
1. An administrator opens **Setup / Settings > Connections > Mobile app**, ticks **The mobile app may be used** and saves.
2. Phones must reach the address of MedyxHMS over https.

The same page lists all signed-in devices. **Sign out** ends the session of a device at once, for example when somebody has lost a phone.

## How do I make two-step sign-in compulsory for all staff?
> url: /SecuritySettings | keywords: two-step for everybody, mfa all staff, require mfa, compulsory two-step, authenticator for all users, force mfa
A SuperAdmin opens **Setup / Settings > Security & Backups**, ticks **Require two-step login for all staff** and saves. Each person sets it up at the next sign-in. Test accounts are excused only inside the hospital's own network.

## How do I answer a privacy request or record a data breach?
> url: /Privacy | open: /Privacy | keywords: privacy request, access request, correction request, data breach, privacy officer, privacy policy, oaic
1. Open **Setup / Settings > Privacy**. Requests from patients are listed with the day by which they must be answered (30 days).
2. Open a request, write the answer and set the status. A copy of the patient's whole record can be made from there.
3. **Record a breach** when personal information may have been lost or seen by the wrong people. The page shows the last day for the assessment. If serious harm is likely, tell the regulator and the people concerned, and note it.
4. Under **Privacy policy** enter the contact person shown to patients.

## How do I see who changed what (audit log)?
> url: /Audit | keywords: audit log, user actions, history, who changed, trace, activity log, who deleted, who changed
Open **Audit Logs** or **User Actions**. Filter by date, entity or user. The log shows who created, changed or opened what and when.

## How do I set up receipt and label printers?
> url: /PrintSettings | keywords: printer, receipt printer, thermal printer, currency, footer
Open **Setup / Settings > Printers**. Set currency symbol and footer text and click **Save settings**. Use **Add printer** for a network printer and **Open test receipt** to test it.

## What happens when the licence expires?
> url: /Dashboard | keywords: licence, license, expired, renew, renewal, blocked, subscription, license ends, renew license
Clinical staff keep access to the pages they need to care for patients: charts, orders, medicines, results, emergency, nursing, wards and theatre. A red notice is shown on every page. Administrative pages are closed until the licence is renewed. A SuperAdmin renews it under **Setup / Settings > License**.

## How do I change the public website?
> url: /Cms | keywords: website, cms, notices, news, home page, public site, web page
Open **Website CMS**. **Pages** edits pages, **Notices** edits news, **Menu** the navigation and **Site Settings** contact details, texts and colours. Booking requests from the website are listed under **Booking Requests**.

## How do I see what people ask the assistant?
> url: /ChatbotAdmin/Analytics | keywords: chatbot admin, assistant settings, chatbot analytics, unanswered questions, ai model, escalations
Open **Chatbot Admin**. **Settings** chooses the model and limits and can rebuild the help index. **Analytics** shows numbers and the questions that had no answer. **Escalations** lists requests for a person to help.

## How do I offer the pages in other languages?
> url: /Languages | keywords: language, languages, translation, translate, Spanish, French, Arabic, offer, standard language
1. Open **Setup / Settings** > **Languages**.
2. Tick the languages people may choose, and select the standard language.
3. Press **Save**. A language list appears at the top of every page.

The translations were made by a computer. Let somebody who speaks the language read the pages before you offer it. The clinical words stay in English until a doctor has approved them.

## How do I approve the clinical words of a language?
> url: /Languages | keywords: approve translation, clinical words, medical terms, translation check, doctor
1. As a doctor, open **Patient Charts** > **Languages** and press **Read the words** next to the language.
2. Compare every line with the English word.
3. Tick the confirmation, add a note if needed and press **Approve**.

From then on the words are shown on all pages in this language. When one word changes in a new version, all clinical words return to English until they are approved again. A doctor or an administrator can press **Withdraw the approval** at any time.

## How do I enter the HPI-I of a doctor or the HPI-O and ABN of a hospital?
> url: /NationalData | keywords: hpi-i, hpi-o, abn, provider identifier, national numbers, healthcare identifiers
1. An administrator opens **Setup / Settings > National Numbers**.
2. Enter the number beside the doctor or hospital and click **Save** in that row.

Other programs receive these numbers through FHIR only when **Also Australian details** was ticked for their access. **Also SNOMED CT codes for vital signs** adds the codes that the Australian standard AU Core demands. Tick it only when the hospital has a SNOMED CT licence.

## How do I switch on SMS reminders for appointments?
> url: /Cms/NotificationSettings | open: Website CMS > Notification Settings | for: Admin | keywords: sms reminder, appointment sms, twilio, africa's talking, country code, sms text, waiting list sms, switch on sms
1. You need an account with one of the two SMS providers. Enter it on **Notification Settings**, switch on SMS and live sending and send a test SMS.
2. At **SMS About Appointments** switch on **Send SMS about appointments to patients who agreed**.
3. Enter the **Country code**, for example +61. Without it numbers that begin with 0 cannot be used.
4. Check both texts. Leave the doctor, the department and the reason out of them.
5. Click **Save Settings**.

Each SMS costs money at your provider. A failed SMS is tried three times. The delivery log shows every attempt.
