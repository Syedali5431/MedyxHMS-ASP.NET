# Diets and kitchen list

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

What each patient of the wards may eat and drink, with food allergies, and the list for the kitchen.

## 2. Purpose

Nobody gets a meal that harms, and nobody who must fast gets one at all.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Diets and Kitchen List | Nursing > Diets and Kitchen List | SuperAdmin, Admin, Doctor, Nurse |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- The list: doctors, nurses, administrators and accounts with the role Staff, which is meant for the kitchen.
- Ordering a diet: doctors and nurses.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Nursing**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- The **list** has one row for each bed. NIL BY MOUTH is violet, food allergies are red.
- The page of a **patient** has the form and all diets of the stay.
- A planned change stands below the present diet with its time.

## 7. Step by step

### How do I order a diet or nil by mouth?

1. Open **Nursing > Diets and Kitchen List** and click the patient, or click **Diet** on the nursing page of the patient.
2. Choose the diet, special needs, texture of the food and thickness of the drinks. For **Nil by mouth** write why and until when.
3. For a change later, enter the time in **From**.
4. If the patient has a food allergy, tick that you have checked the diet against it, and click **Order diet**.

A new diet replaces the one before. A planned change can be taken back until it starts.

### How do I print the list for the kitchen?

1. Open **Nursing > Diets and Kitchen List**. Choose a ward if you need only one.
2. Click **Print**.

The list shows bed, diet, food allergies, texture, drinks and notes, and no diagnosis. Print a new one before every meal. **No diet ordered** means: ask the ward, do not guess. An account with the role Staff sees this list and nothing of the charts.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Print** | Diets and Kitchen List | Opens a version for the printer. |
| **Show** | Diets and Kitchen List | Shows only the rows that match your choice. Nothing is changed. |
| **Kitchen list** | Diet Order | Goes to the list. |
| **Order diet** | Diet Order | Opens the form for a new entry, or saves it when you are already on the form. |

## 9. Important form fields

**Diet Order**

| Field | Required | Kind |
|---|---|---|
| Diet | Yes | choose from a list |
| Reason for taking it back | Yes | text |
| From | No | date and time |
| Diabetic | No | tick box |
| Low salt | No | tick box |
| Low fat | No | tick box |
| Kidney diet | No | tick box |
| High energy | No | tick box |
| High protein | No | tick box |
| Gluten free | No | tick box |
| Lactose free | No | tick box |
| Vegetarian | No | tick box |
| Vegan | No | tick box |
| Halal | No | tick box |

The form has 6 more optional or less used fields.

## 10. Example

1. A patient with an allergy to peanuts is admitted. The nurse orders halal food and confirms the allergy.
2. The operation is tomorrow, so she plans nil by mouth from midnight.
3. The kitchen prints the list before breakfast and leaves this bed out.
4. After the operation the nurse orders clear fluids.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Diets of the wards, as the kitchen prints them](../screenshots/kitchen-list.png)

*Diets of the wards, as the kitchen prints them. Page `/Diet`, signed in as Nurse.*

![Diets of a patient](../screenshots/diet-order.png)

*Diets of a patient. Page `/Diet/Stay/{id}`, signed in as Nurse.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "Write why the patient must not eat or drink, and until when." | Nobody should fast longer than needed. |
| "This patient has allergies that matter for the food" | Read them, check the diet and tick the box. |
| "This diet has started. Order a new one instead." | Only planned changes can be taken back. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**What does the kitchen see?**

Bed, name, number, diet, allergies and the note. No diagnosis and no chart.

**An allergy was added later. Is it on the list?**

Yes, at once, with the mark that it is newer than the diet.

**Which scale is used for textures?**

The names follow the IDDSI levels from 0 to 7.

> **Safety:** The program does not know what is in a meal. The kitchen compares the allergies with the ingredients.

## 15. Related modules

- [Nursing](module-nursing.md)
- [Inpatients, beds and discharge](module-inpatients.md)
