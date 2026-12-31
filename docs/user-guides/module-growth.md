# Growth charts

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Weight, length, head circumference and body mass index of a child, drawn with the percentiles of a reference that the hospital has approved.

## 2. Purpose

A child who grows differently is seen in one picture, and the numbers behind the curves have a known source.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Growth Charts | Patient Charts > Growth Charts | SuperAdmin, Admin, Doctor, Nurse, Pharmacist, Lab Technician, Pathologist, Radiologist |
| Growth References | Patient Charts > Growth References | SuperAdmin, Admin, Doctor |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.
- Reading: everybody who may read charts.
- Recording, weeks at birth and striking out: doctors and nurses.
- Loading a reference: doctors and administrators. Approving, rejecting and taking out of use: doctors, and never the one who loaded it.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Patient Charts**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- Four **pictures**: red is the child, blue the percentiles 3, 10, 25, 50, 75, 90 and 97.
- The **table** below has every value with percentile and z, also those of the vital signs.
- At the bottom is the **source** of the reference.

## 7. Step by step

### How do I record the growth of a child?

1. Open **Patient Charts > Growth Charts** and choose the child, or click **Growth** in the chart of the child.
2. Open **Record a measurement**, enter the day and the values: weight in kilograms, length or height and head circumference in centimetres.
3. Choose **Lying** or **Standing**. The curves for the two are different.
4. Click **Save**.

For a child born before 37 weeks enter the weeks at birth and click **Save weeks**. The page then uses the corrected age until the age the hospital has set. Weight and height from the vital signs are shown on the same page. A wrong value is struck out with a reason. A percentile is no diagnosis.

### Why does the growth chart show no percentiles?

There are four reasons. No growth reference has been approved. The approved one does not cover this age. The sex at birth is not recorded as male or female. Or the child was born early and has not reached the day it was due.

### How do I put a growth reference into use?

1. Open **Patient Charts > Growth References**.
2. Enter the ages and click **Load as a draft** under the CDC growth charts, or load a table of your own with its source and your right to use it.
3. A different doctor opens **Tables and values to compare with the source**, compares, enters the approving authority and clicks **Approve**.

Two references cannot be in use for the same age. To change one, click **Take out of use** first.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Back to the chart** | Growth | Goes to the list. |
| **Print** | Growth | Opens a version for the printer. |
| **Save** | Growth | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Save weeks** | Growth | Saves this step with your name and the time. |
| **Strike out** | Growth | It marks a wrong entry as entered in error. The entry stays visible, crossed out, with your reason. Clinical entries are never deleted. |
| **Approve** | Growth References | Records your decision with your name and the time. |
| **Reject** | Growth References | Stops the entry. A reason is usually required. |

## 9. Important form fields

**Growth**

| Field | Required | Kind |
|---|---|---|
| Day | Yes | date |
| Weeks at birth | Yes | number |
| Days | Yes | number |
| Weight (kg) | No | number |
| Length or height (cm) | No | number |
| Measured | No | choose from a list |
| Head circumference (cm) | No | number |
| Note | No | text |

**Growth References**

| Field | Required | Kind |
|---|---|---|
| From (months) | Yes | number |
| Until (months) | Yes | number |
| Name | Yes | text |
| Source | Yes | text |
| Why you may use it | Yes | text |
| File | Yes | file |
| Approving authority or reason | Yes | text |

## 10. Example

1. A nurse weighs a girl of nine months and measures her lying down.
2. She opens Growth from the chart and enters the three values.
3. The points follow the curve of 50. The girl was born after 34 weeks, so the page uses the corrected age and says so.
4. The doctor looks at the picture with the parents and prints it.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Growth of a child with the percentiles of the approved reference](../screenshots/growth-chart.png)

*Growth of a child with the percentiles of the approved reference. Page `/Growth/Patient/{id}`, signed in as Nurse.*

![Recording a measurement](../screenshots/growth-record.png)

*Recording a measurement. Page `/Growth/Patient/{id}`, signed in as Nurse.*

![Growth references with source and approval](../screenshots/growth-references.png)

*Growth references with source and approval. Page `/Growth/References`, signed in as Doctor.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| "The weight must be from 0.2 to 300 kg. Enter kilograms, not grams." | Enter 9.7, not 9700. |
| "A different doctor must approve a reference you loaded." | Ask a colleague to compare the tables with the source and to approve. |
| "… is in use for some of the same ages" | Take the other reference out of use, or load the new one for other ages. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Which reference comes with the program?**

The growth charts of the CDC from the year 2000. The WHO allows commercial use of its tables only with permission, so they are not included. A hospital that has the permission can load them.

**Why does the body mass index only say above 97th?**

The CDC says that its table does not describe such values well.

**Does the page warn when a child crosses the lines?**

No. There is no rule for this that fits every child. A doctor judges the picture.

> **Safety:** A percentile is no diagnosis. Which reference is used, at which ages, and until when the corrected age counts is decided by the medical board.

## 15. Related modules

- [Patient chart (electronic health record)](module-patient-chart.md)
- [Nursing](module-nursing.md)
