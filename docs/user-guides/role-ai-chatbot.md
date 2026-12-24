# AI chatbot guide

[All guides](INDEX.md)

The assistant explains how to use MedyxHMS. Ask it in your own words. It runs on the computer of the hospital and answers from these guides.

## Your first day

1. Click the round button at the bottom right.
2. Read the notice and click **I agree, start**.
3. Click a suggestion or type a question.

## Your work, step by step

### Ask how to do something

1. Type for example "How do I register a patient?".
2. Follow the steps. The link opens the page.
3. Ask further: "And how do I add the insurance?" The assistant remembers the conversation.

![A conversation with a follow-up question](../screenshots/ai-chatbot-conversation.png)

*A conversation with a follow-up question. Page `/Patient/Create`, signed in as Receptionist.*

More: [Help assistant (AI chatbot)](module-assistant.md)

### Get help on the page you see

1. Open the page, then the assistant.
2. Ask "Why is this form not saving?" It names the fields that are empty or wrong.
3. To learn about one button or field, click **Point at something** and then the button.

![The assistant names the fields that are still empty](../screenshots/ai-chatbot-page-help.png)

*The assistant names the fields that are still empty. Page `/Patient/Create`, signed in as Receptionist.*

More: [Help assistant (AI chatbot)](module-assistant.md)

### Ask a person

1. Click **Ask a person** under an answer.
2. Your administrators get the question and the conversation.

![The assistant with suggestions for the page](../screenshots/ai-chatbot.png)

*The assistant with suggestions for the page. Page `/Nursing`, signed in as Nurse.*

More: [Help assistant (AI chatbot)](module-assistant.md)

### Set it up (administrators)

1. Open **Chatbot Admin > Settings**.
2. Choose the model and the limits. Click **Read help again** after help texts were changed.
3. Look at **Analytics** for questions that had no answer.

![Settings of the assistant](../screenshots/ai-chatbot-settings.png)

*Settings of the assistant. Page `/ChatbotAdmin/Settings`, signed in as Admin.*

More: [Help assistant (AI chatbot)](module-assistant.md), [Administration](module-administration.md)

### Learn what a page is for

1. Open the page and then the assistant.
2. Click **About this page**. It explains the page, its fields and its buttons.
3. Click **helpful** or **not helpful**, so that the guides can be improved.

More: [Help assistant (AI chatbot)](module-assistant.md)

## Not possible with this role

- It gives no medical advice: no diagnosis, no doses, no treatment.
- It does not see patient records and cannot enter or change anything.
- It does not know everything. When it finds nothing in the guides it says so.
- Languages other than English need the language model, and the hospital must switch them on. Urdu is not reliable with the current model.

## Rules to remember

- Do not type names or numbers of patients. Known patterns are removed, but do not rely on it.
- Compare the answer with the page in front of you.

## Questions

**Is my question sent to the internet?**

No, the model runs in the hospital, unless your administrator has set up an external service. Then the notice says so.

**Why did it refuse my question?**

Questions about treatment, passwords or ways around the rules are not answered.

**It is slow.**

Most answers come at once. Some need the language model, which takes longer on a computer without a graphics card.
