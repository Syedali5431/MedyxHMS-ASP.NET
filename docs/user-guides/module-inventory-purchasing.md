# Inventory and purchasing

[All guides](INDEX.md) · [Getting started](module-getting-started.md)

## 1. Module overview

Supplies, stock movements, requests, purchase orders, vendor bills, expiry and transfers between hospitals.

## 2. Purpose

Supplies are there when needed, and every purchase is approved.

## 3. Who can access it

These roles have the pages in their menu. Your hospital can give one person several roles.

| Page | In the menu under | Roles |
|---|---|---|
| Inventory | Inventory > Items | All staff |
| Add Inventory Item | Inventory > Add Item | SuperAdmin, Admin |
| Low Stock Items | Inventory > Low Stock | All staff |
| Record Consumption | Inventory > Record Consumption | All staff |
| Consumption Report | Inventory > Consumption Report | All staff |
| Purchase Requests | Purchasing > Requests and Orders | All staff |
| Expiry Dates | Purchasing > Expiry Dates | All staff |
| Stock Transfers | Purchasing > Stock Transfers | SuperAdmin, Admin, Accountant |
| Purchase Bills | Inventory > Purchase Bills | SuperAdmin, Admin, Accountant, Pharmacist |
| Vendors | Inventory > Vendors | SuperAdmin, Admin, Accountant, Pharmacist |

## 4. Required permissions

- A role from the table above.
- The module is switched on for the hospital and for you, and is part of the licence.
- Access to the hospital whose records you want to see.

## 5. How to open it

1. Sign in and look at the menu on the left.
2. Click **Inventory**, then the page you need (see the table above).
3. Not in your menu? Then your role does not include it. Ask your administrator.

## 6. The main screen

- **Items** lists stock; **Low Stock** what must be ordered.
- **Requests and Orders** shows requests waiting for approval and open orders.
- **Purchase Bills** shows vendor invoices from draft to paid.

## 7. Step by step

### How do I check the stock of supplies?

Open **Inventory > Items** and search for the item. **Low Stock** lists items at or below their reorder level. Medicines are not here: see **Pharmacy > Medicines**.

### How do I add stock or a new item?

1. For an existing item: open **Inventory > Items** and click **Stock In/Out**. Choose the transaction type, enter the quantity and cost, and click **Record Transaction**.
2. For a new item: open **Inventory > Add Item**, fill in the form and click **Save**.

Goods that come with a purchase bill are added by receiving the bill.

### How do I record supplies used on a ward?

1. Open **Inventory > Record Consumption**.
2. Choose the item and enter quantity and department or ward.
3. To bill it, choose the patient and tick **Charge to the patient's bill**.
4. Click **Issue items**.

### How do I ask for supplies to be bought?

1. Open **Purchasing > Requests and Orders** and open **Request items**.
2. Enter the department, when the items are needed and why.
3. Choose stock items or describe what you need, with quantities, and click **Send for approval**.

Accounts or an administrator approve or refuse the request.

### How do I create a purchase order?

1. Open **Purchasing > Requests and Orders**. Open an approved request, or click **New purchase order**.
2. Choose the vendor and enter quantities and unit costs.
3. Click **Create purchase order** and print it for the vendor.
4. When the vendor's invoice arrives, open the order and create the purchase bill from it.

### How do I enter and pay a vendor's bill?

1. Open **Inventory > Purchase Bills** and click **New Purchase Bill**, or create it from a purchase order.
2. Choose the vendor, enter the invoice number and dates and click **Create draft**.
3. Add the items and click **Submit for approval**.
4. After approval, receive the goods. The stock is then increased.
5. Record the payment on the same page.

### How do I see which items expire soon?

Open **Purchasing > Expiry Dates**, enter the number of days and click **Show**. The list shows batches of supplies and medicines.

### How do I move stock to another hospital?

Open **Purchasing > Stock Transfers**. Choose the item, the hospital, the quantity and the reason and click **Move**. You cannot move more than there is.

### How do I add a vendor?

Open **Inventory > Vendors** and click **Add Vendor**. Enter name, category and payment terms, and the contact and bank details. Click **Save**.

## 8. Important buttons

| Button | On the page | What it does |
|---|---|---|
| **Add Item** | Inventory | Opens the form for a new entry, or saves it when you are already on the form. |
| **Filter** | Inventory | Shows only the rows that match your choice. Nothing is changed. |
| **Reset** | Inventory | Removes the filters and shows everything again. |
| **Edit** | Inventory | Opens the entry so that you can change it, or saves the change. |
| **Save** | Add Inventory Item | It checks the form and stores it. If a required field is empty or wrong, nothing is stored and the field is marked in red. |
| **Cancel** | Add Inventory Item | Leaves the page without saving. |
| **All Items** | Low Stock Items | Goes to the list. |
| **Issue items** | Record Consumption | Opens the form for a new entry, or saves it when you are already on the form. |
| **Show** | Consumption Report | Shows only the rows that match your choice. Nothing is changed. |
| **New purchase order** | Purchase Requests | Opens the form for a new entry, or saves it when you are already on the form. |
| **Approve** | Purchase Requests | Records your decision with your name and the time. |
| **Reject** | Purchase Requests | Stops the entry. A reason is usually required. |
| **Create order** | Purchase Requests | Opens the form for a new entry, or saves it when you are already on the form. |
| **Create purchase order** | New Purchase Order | Opens the form for a new entry, or saves it when you are already on the form. |
| **Print** | Purchase Order | Opens a version for the printer. |
| **All orders** | Purchase Order | Goes to the list. |
| **New Purchase Bill** | Purchase Bills | Opens the form for a new entry, or saves it when you are already on the form. |
| **Add Vendor** | Vendors | Opens the form for a new entry, or saves it when you are already on the form. |
| **Search** | Vendors | Shows only the rows that match your choice. Nothing is changed. |

## 9. Important form fields

**Add Inventory Item**

| Field | Required | Kind |
|---|---|---|
| Name | Yes | text |
| Current Stock | Yes | number |
| Minimum Stock | Yes | number |
| Reorder Level | Yes | number |
| Unit Cost | Yes | number |
| Item Code | No | text |
| Category | No | choose from a list |
| Unit | No | text |
| Vendor | No | choose from a list |
| Storage Location | No | text |
| Active | No | tick box |

**Add Transaction**

| Field | Required | Kind |
|---|---|---|
| Item | Yes | choose from a list |
| Transaction Type | Yes | choose from a list |
| Quantity | Yes | number |
| Unit Cost | Yes | number |
| Reference # | No | text |
| Remarks | No | text |

**Record Consumption**

| Field | Required | Kind |
|---|---|---|
| Item | Yes | choose from a list |
| Quantity | Yes | number |
| Department / ward | Yes | text |
| Patient (optional) | No | choose from a list |
| Charge to the patient's bill | No | tick box |
| Price per unit (if charged) | No | number |
| Notes | No | text |

**Purchase Requests**

| Field | Required | Kind |
|---|---|---|
| Department | Yes | text |
| Needed by | Yes | date |
| Why | Yes | text |
| Stock item 1 | No | choose from a list |
| Description 1 | No | text |
| Quantity 1 | No | number |
| Stock item 2 | No | choose from a list |
| Description 2 | No | text |
| Quantity 2 | No | number |
| Stock item 3 | No | choose from a list |
| Description 3 | No | text |
| Quantity 3 | No | number |
| Stock item 4 | No | choose from a list |
| Description 4 | No | text |

The form has 5 more optional or less used fields.

**New Purchase Order**

| Field | Required | Kind |
|---|---|---|
| Vendor | Yes | choose from a list |
| Expected on | Yes | date |
| Notes for the vendor | No | text |
| Stock item 1 | No | choose from a list |
| Description 1 | No | text |
| Quantity 1 | No | number |
| Unit cost 1 | No | number |
| Stock item 2 | No | choose from a list |
| Description 2 | No | text |
| Quantity 2 | No | number |
| Unit cost 2 | No | number |
| Stock item 3 | No | choose from a list |
| Description 3 | No | text |
| Quantity 3 | No | number |

The form has 9 more optional or less used fields.

## 10. Example

1. A ward asks for gloves under **Request items**.
2. The administrator approves. The order is created and printed.
3. The goods arrive with the invoice. The bill is created from the order, approved and received: the stock increases.
4. The payment is recorded on the bill.

## 11. Screenshots

All pictures come from the running application with invented patients.

![Inventory items](../screenshots/inventory-items.png)

*Inventory items. Page `/Inventory`, signed in as Admin.*

![Items that must be ordered](../screenshots/inventory-low-stock.png)

*Items that must be ordered. Page `/Inventory/LowStock`, signed in as Admin.*

![Purchase requests and orders](../screenshots/purchasing.png)

*Purchase requests and orders. Page `/Procurement`, signed in as Admin.*

![A purchase order](../screenshots/purchase-order.png)

*A purchase order. Page `/Procurement/OrderDetails/{id}`, signed in as Admin.*

![Items and medicines that expire soon](../screenshots/expiry-dates.png)

*Items and medicines that expire soon. Page `/Procurement/Expiry?days=365`, signed in as Pharmacist.*

![Moving stock to another hospital](../screenshots/stock-transfers.png)

*Moving stock to another hospital. Page `/Procurement/Transfers`, signed in as Admin.*

![Vendors](../screenshots/vendors.png)

*Vendors. Page `/Vendors`, signed in as Admin.*

## 12. Common errors

| Message or problem | What to do |
|---|---|
| More is moved than there is in stock | Check the stock of this hospital. |
| "This request has already been decided." | Reload the page. |

## 13. Troubleshooting

- A list is empty or a record is missing: check the hospital at the top of the page and clear the filters.
- A form does not save: look for red messages, also in folded parts of the form.
- A page is closed to you: ask an administrator whether your role or the module is missing.
- Still stuck: click the round **Help** button and ask the assistant (see [Help assistant (AI chatbot)](module-assistant.md)).

## 14. Frequently asked questions

**Where are medicines?**

Under **Pharmacy > Medicines**. The expiry list shows both.

**Who approves?**

Accounts or an administrator.

## 15. Related modules

- [Pharmacy](module-pharmacy.md)
- [Billing and finance](module-billing.md)
