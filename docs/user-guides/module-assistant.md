# Help assistant (AI chatbot)

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Ask in your own words how to use MedyxHMS. The assistant runs inside the hospital and answers from this documentation.

> **Not included:** Reading or changing records, and medical advice. Answers in other languages need the language model and are offered only for languages the administrator has switched on.

## 2. Purpose

Get help at the moment you need it, on the page you are on.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Help Assistant Settings | Chatbot Admin > Settings | SuperAdmin, Admin |
| Chatbot Analytics | Chatbot Admin > Analytics | SuperAdmin, Admin |
| Chatbot Escalations | Chatbot Admin > Escalations | SuperAdmin, Admin |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- The assistant itself: everybody, also without signing in on the public pages if your hospital allows it.
- Settings and analytics: Admin or SuperAdmin.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Chatbot Admin**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The **round button** at the bottom right opens the assistant on every page.
- Suggestions fit the page you are on. **About this page** explains its fields and buttons.
- Under each answer: links to the page, **helpful / not helpful**, and **Ask a person**.

## 7. Step by step

### Who can help me if the assistant cannot?

Click **Ask a person** under an answer. Your question goes to the administrators of your hospital with the conversation. For urgent clinical matters call the person in charge directly.

### What can this assistant do?

It explains how to use MedyxHMS: where a page is, which steps to take, what the fields and buttons of the page you are on mean, and why a page may be closed to you. It cannot see patient records, cannot change anything and gives no medical advice. Check important information on the page itself.

### How do I see what people ask the assistant?

Open **Chatbot Admin**. **Settings** chooses the model and limits and can rebuild the help index. **Analytics** shows numbers and the questions that had no answer. **Escalations** lists requests for a person to help.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Save Settings** | Help Assistant Settings | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Filter** | Chatbot Escalations | Shows only the rows that match your choice. Nothing is changed. |

## 9. Important form fields

**Help Assistant Settings**

| Field | Required | Kind |
|---|---|---|
| Temperature | Yes | text |
| Max Tokens | Yes | number |
| Certainty needed (0 to 1) | Yes | text |
| Hourly Usage Limit | Yes | number |
| Transcript Retention (days) | Yes | number |
| Event Log Retention (days) | Yes | number |
| Assistant is on | No | tick box |
| Offer "Ask a person" | No | tick box |
| Answer in other languages (needs the model) | No | tick box |
| Enabled For Patients | No | tick box |
| Enabled For Staff | No | tick box |
| Enabled For Admins | No | tick box |
| Model | No | choose from a list |
| Languages (codes, with commas) | No | text |

The form has 4 more optional or less used fields.

## 10. Example

1. You are on **Add Patient** and the form does not save. You ask "Why is this not saving?"
2. The assistant names the fields that are still empty on your page.
3. You ask "And how do I add the insurance?" It understands the connection and gives the steps with a link.

## 11. Screenshots

All pictures come from the running application with invented patients.

![The assistant with suggestions for the page](../screenshots/ai-chatbot.png)

*The assistant with suggestions for the page. Page `/Nursing`, signed in as Nurse.*

![A conversation with a follow-up question](../screenshots/ai-chatbot-conversation.png)

*A conversation with a follow-up question. Page `/Patient/Create`, signed in as Receptionist.*

![The assistant names the fields that are still empty](../screenshots/ai-chatbot-page-help.png)

*The assistant names the fields that are still empty. Page `/Patient/Create`, signed in as Receptionist.*

![Questions about treatment are not answered](../screenshots/ai-chatbot-refusal.png)

*Questions about treatment are not answered. Page `/Emar`, signed in as Nurse.*

![Settings of the assistant](../screenshots/ai-chatbot-settings.png)

*Settings of the assistant. Page `/ChatbotAdmin/Settings`, signed in as Admin.*

![Use of the assistant and questions without an answer](../screenshots/ai-chatbot-analytics.png)

*Use of the assistant and questions without an answer. Page `/ChatbotAdmin/Analytics`, signed in as Admin.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| The assistant says it found nothing | Use other words, or click **Ask a person**. |
| The answer says a page is closed to you | Your role does not include it. The answer names who can do it. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Does it see patient records?**

No.

**Is my question sent to the internet?**

No, unless your administrator has set up an external service. Then the consent text says so.

**Can it enter something for me?**

No. It explains, you act.

**Does it work without the language model?**

Yes. It then answers with the help text itself.

> **Safety:** The assistant gives no medical advice and must not be used for treatment decisions. Do not type patient names.

## 15. Related modules

- [Getting started](module-getting-started.md)
- [Administration](module-administration.md)
