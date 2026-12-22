# Set up Hotcakes for California digital product sales tax (January 1, 2027)

Starting **January 1, 2027**, California taxes prewritten software and software as a service (SaaS),
whether it is delivered on media, downloaded, or used remotely (SB 122, Stats. 2026, Ch. 23). On the
same date, CDTFA notice L-1048 raises the district tax in the cities of **Bell** and **Lomita**. This
guide shows how to set up Hotcakes Commerce 03.13.00 for both changes with its built-in (native)
taxes or with Avalara.

> **This guide is not tax advice.** Taxability depends on what you sell and how you sell it. Confirm
> your product list and rates with a tax professional and with the
> [CDTFA guide for digital products](https://cdtfa.ca.gov/industry/retailers-and-purchasers-of-digital-products/).

## Quick path

| If you use... | Do this before January 1, 2027 | Do this on January 1, 2027 |
|---|---|---|
| Native taxes | Create a "Prewritten Software / SaaS" tax schedule, assign products, mark digital products non-shipping | Enter the new California rates (Bell, Lomita, and every California rate on your software schedule) |
| Avalara | Name the software tax schedule after its AvaTax tax code, mark digital products non-shipping, run a test order | Nothing: Avalara applies the new rates |

Hotcakes has no effective dates on tax rates yet. A rate you enter applies to every calculation from
that moment on, so make the rate changes on the day they take effect, not before.

## 1. Decide what is taxable

| Category | Examples | California treatment from 2027-01-01 |
|---|---|---|
| Taxable digital products | Prewritten software on media, downloaded, or accessed remotely; SaaS | Taxable |
| Excluded digital products | Digital music, audiobooks, ringtones, movies and video, digital books, digital visual art, digital video games, digital assets (crypto, NFTs), infrastructure and platform services (IaaS, PaaS) | Not taxed as digital products |
| Exempt | Custom software (the separately stated customization), services that are mainly human effort delivered electronically, rights to reproduce for distribution, sales for resale | Not taxed |
| Maintenance contracts | Mandatory maintenance | Taxable |
| | Optional contract: separately stated support or repair / updates | Support nontaxable, updates taxable |
| | Optional lump-sum contract priced at or below the software | 25% taxable, 75% nontaxable |

When a maintenance contract is optional, consider selling support and updates as separate products so
each one can use the right tax schedule.

## 2. Native taxes

Go to **Admin → Configuration → Taxes** (tax schedules).

1. **Create a tax schedule** named, for example, `Prewritten Software / SaaS`.
2. **Assign products.** Put taxable software and SaaS products on that schedule. Put excluded digital
   products on a schedule with no California rows, or select **Tax Exempt** on the product.
3. **Mark digital products non-shipping.** On each electronically delivered product, select
   **Is a Non-Shipping Product**. Hotcakes then taxes the line by the customer's billing address, and
   falls back to the shipping address and the customer's saved addresses when the billing address is
   missing.
4. **Enter California combined rates.** Each row's rate is the combined state, county and district
   rate for that location. Use the row fields to target a location:

   | Field | Use it for |
   |---|---|
   | Country, Region | `USA`, `CA` |
   | Postal Code | An exact ZIP code |
   | City | A city name, such as `Bell`, for city-level district rates |
   | Jurisdiction Code | Your own label, such as the CDTFA district code (`E07`), shown in reports |

   The most specific matching row wins: a matching postal code counts most, then city, then region.
   For example, a `CA` + `Bell` row beats a `CA`-only row for a Bell address.
5. **Load many rates at once (optional).** In the schedule editor, paste rows into **Import / Export
   Rates**. You can paste CSV text or rows copied from a spreadsheet such as the CDTFA rate list, with
   a header row (columns such as `Location`, `Rate`, `District Code`). Select **Check Import**, fix any
   reported lines, then choose **Add to existing rates** or **Replace all rates in this schedule** and
   select **Import Rates**. Use **Export Rates (CSV)** to keep a backup before you replace rates.
6. **Edit a rate** with the edit link on its row; change the values and select **Save**.

### On January 1, 2027

Change these rows on the effective date (for example, just after midnight Pacific time):

| City | Rate before | Rate from 2027-01-01 | New district code |
|---|---|---|---|
| Bell | 10.250% | **11.250%** | E07 |
| Lomita | 11.000% | **11.250%** | E09 (was D70) |

Kingsburg (8.975%) and Truckee (9.000%) district taxes continue with no expiration, so those rates do
not change.

Because rates are matched when tax is calculated, the new rate also applies when an older open order
or cart is recalculated after you change it.

### Exemption certificates

On **Admin → People → (customer)**, use **Tax Exemption Certificates** to record a customer's
certificate:

| Type | Effect on covered lines |
|---|---|
| Resale | No tax |
| Out-of-state use (CDTFA-230-DPO) | No tax |
| Direct payment | No tax |
| Multiple points of use (CDTFA-230-MPU) | Only the **Taxable Percent** (the California share) is taxed |

A certificate applies only on its valid dates and to the tax schedules you check (none checked means
all). The certificate number is recorded on each order line it applies to. Keep the signed
certificate in your own records; Hotcakes does not store certificate documents.

### Check your setup

- [ ] Place a test order for a software product with a California billing address in Bell. The tax
      equals the Bell combined rate.
- [ ] Place the same order with a billing address outside California. No California tax applies.
- [ ] Open **Reports → Sales Tax Report** and check the **Tax by Jurisdiction** section. It lists
      taxable and nontaxable sales and tax collected by tax schedule and jurisdiction code, and can be
      downloaded as CSV for your return.

## 3. Avalara

With Avalara, rates are maintained by Avalara, including the January 2027 changes.

1. **Name the tax schedule after its AvaTax tax code.** Hotcakes sends each line's tax schedule name
   to AvaTax as the line's tax code. Create a schedule whose name is the AvaTax tax code Avalara
   assigns to prewritten software or SaaS for your account, and assign those products to it. Confirm
   the code with Avalara.
2. **Mark digital products non-shipping.** Non-shipping lines are sent to AvaTax with the billing
   address as their destination.
3. **Turn on Debug Mode** in the Avalara tax provider settings while you test, so Hotcakes writes
   diagnostic log entries and order notes for AvaTax calls. Turn it off afterward.
4. **Place a test transaction** in your AvaTax sandbox for a software product with a California
   address, and check the tax and tax code in AvaTax.

## Current limitations

| Limitation | What to do |
|---|---|
| No effective or expiration dates on tax rates | Change rates on the day they take effect. |
| Mixed carts on Avalara may show tax on the wrong line (fix planned for 03.14.00) | Check order totals; line-level tax may need review. |
| No report of yearly digital sales per customer (the $5,000,000 direct-payment threshold) | Track large purchasers outside Hotcakes. |

## Next step

Make a list of your software and SaaS products and their tax schedules now, and put a reminder in
your calendar for January 1, 2027 to change the Bell and Lomita rates.
