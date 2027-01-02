# Nexo Clinic: project status

Last updated 2 January 2027. The website is live at clinic.nexolyne.com. It shows finished work after the next publish.

| ✅ | 🟡 | ⬜ | 👤 |
| --- | --- | --- | --- |
| Done | Partly done, or waiting for your review | Still to do | Only you can do it |

## At a glance

<!-- glance -->
| Part | Progress | |
| --- | --- | ---: |
| Pages of the website | 🟩🟩🟩🟩🟩🟩🟩🟩🟩⬜ | 92% |
| Many clinics on one website | 🟩🟩🟩🟩🟩🟩🟩🟩🟩🟨 | 95% |
| Patients shared by national code, with a private history in each clinic | 🟩🟩🟩🟩🟩🟩🟩🟩🟩🟨 | 94% |
| Accounts and sign-up | 🟩🟩🟩🟩🟩🟨🟨🟨🟨🟨 | 75% |
| Subscriptions and payment | 🟩🟩🟩🟩🟩🟩🟩🟨🟨⬜ | 82% |
| The clinic's own brand | 🟩🟩⬜⬜⬜⬜⬜⬜⬜⬜ | 25% |
| Printed pages and reports | 🟨🟨⬜⬜⬜⬜⬜⬜⬜⬜ | 10% |
| Sending documents from one clinic to another | 🟨🟨⬜⬜⬜⬜⬜⬜⬜⬜ | 10% |
| Phone app for patients | 🟩⬜⬜⬜⬜⬜⬜⬜⬜⬜ | 8% |
| The new look | 🟩🟩🟩🟩🟩🟨🟨🟨⬜⬜ | 62% |
| Safety and running the server | 🟩🟩🟩🟨⬜⬜⬜⬜⬜⬜ | 35% |
| **Everything together** | 🟩🟩🟩🟩🟨🟨⬜⬜⬜⬜ | **51%** |
<!-- /glance -->

Counted from the lists in the [product goals](EXPECTATIONS.md) and below. Done counts fully, and partly done counts half.

## Pages that are ready

Every page was opened with sample data on 2 January 2027. A page is ready when it opens and works.

### Website

| Pages for | Ready | Number | In the new look |
| --- | --- | --- | --- |
| Visitors: home page, privacy, signing in and signing up | <!--12/12-->🟩🟩🟩🟩🟩🟩🟩🟩🟩🟩 100% | 12 of 12 | 11 |
| Patients: home, history, one visit, account, confirming the phone, password | <!--6/6-->🟩🟩🟩🟩🟩🟩🟩🟩🟩🟩 100% | 6 of 6 | 6 |
| Clinics: the dashboard and everything in its menu | <!--133/146-->🟩🟩🟩🟩🟩🟩🟩🟩🟩⬜ 91% | 133 of 146 | 1 |
| Super admin: clinics, plans, prices, companies, database | <!--17/18-->🟩🟩🟩🟩🟩🟩🟩🟩🟩⬜ 94% | 17 of 18 | 0 |
| **All pages** | <!--168/182-->🟩🟩🟩🟩🟩🟩🟩🟩🟩⬜ 92% | **168 of 182** | **18** |

The 14 pages that are missing: 3 for clinic branches, 3 for the waitlist, 3 for sending documents, 2 for the details of a document, 2 for the audit trail, and the question before a role is deleted.

### Phone app

| Android and iPhone | Ready | Number |
| --- | --- | --- |
| Screens designed and approved | <!--24/24-->🟩🟩🟩🟩🟩🟩🟩🟩🟩🟩 100% | 24 of 24 |
| Screens built | <!--0/24-->⬜⬜⬜⬜⬜⬜⬜⬜⬜⬜ 0% | 0 of 24 |

The designs are in [Figma](https://www.figma.com/design/6oLrHUOPeUQlOUJ9gKG7zy).

## Now working on

- 🟡 **Home page for visitors,** with the real plans and prices. Waiting for your review, pull request 14. It also repairs the appointment list, which crashed as soon as a clinic had one appointment.
- ⬜ **Sending documents from one clinic to another,** with an inbox. The process is described in the [product goals](EXPECTATIONS.md#5-sending-documents-from-one-clinic-to-another).
- ⬜ **A guide for users,** step by step.

## 👤 What needs you

Before the next publish:

- 👤 Review pull request 14. Read the new privacy page too, because it speaks for you.
- 👤 Put your real plans and prices in the plan list. The home page shows them to everybody, and three of them are examples.
- 👤 Publish: on the server, `sudo bash /opt/nexoclinic/Scripts/update.sh`.

After it:

- 👤 Switch on an SMS company. Without one, patients can sign up but not open their records.
- 👤 Fill in the mail settings on the server, so that emails are sent.
- 👤 Each clinic enters what every insurance pays. An insurance without a percentage pays nothing.
- 👤 Each clinic says once for each existing patient that the phone number is the patient's own. It is one click on the patient's page, and until then that patient cannot see the clinic's records.
- 👤 Check patients whose supplementary insurance was chosen on the old form. It may be a different company.
- 👤 Check existing prices: any that were typed in as rial now read ten times too high.

## Before it is safe to grow

- ✅ **The real server:** address, secure connection, publishing with one command, and going back if the new version fails.
- ✅ **Backups** every night, locked with a password, and a command that proves they can be restored.
- ✅ **Database upgrades** by themselves on PostgreSQL.
- ⬜ **Upgrade from .NET 9 to .NET 10.** Microsoft stopped security updates for .NET 9 on 10 November 2026.
- ⬜ **Automated builds and error monitoring.** A health check exists.
- ⬜ **Save every change to the audit log.** The last change in a request can be lost.
- ⬜ **Limit repeated API login attempts.**
- 🟡 **Load nothing from other sites.** The pages for visitors and patients do not. The dashboard still loads scripts, styles and icons from them.
- ⬜ **SQL Server,** only if a clinic will use it: run upgrade scripts 18 to 26 on a copy after a backup, test everything, and test the copy to PostgreSQL.
- ⬜ **The old test project** `RoyaClinic.Website.Tests` does not compile. Repair or remove it.

## Still to do on the website

Pages:

- ⬜ Add, view and edit a clinic branch. The pages exist but do not open.
- ⬜ Add a patient to the waitlist, waitlist details and waitlist statistics.
- ⬜ Document details and preview.
- ⬜ Audit trail for one record, and audit statistics.
- ⬜ Confirmation page for deleting a role.
- ⬜ Dashboard daily schedule: patient search and save do nothing.

Details:

- ⬜ The dashboard in the new look, with the clinic's own name and logo.
- ⬜ Persian dates on 16 dashboard pages. They show Gregorian dates.
- ⬜ 114 messages in the dashboard are still in English.
- ⬜ Limit each user to their own branches.
- ⬜ Editing an appointment status clears its English name.
- ⬜ Decide on tables that no page uses: salary payments, recurring availability, no-show reasons, cancellation reasons and notification preferences.

## ✅ Finished

| Work | Pull request |
| --- | --- |
| ✅ Access control and core repairs | 1 |
| ✅ Billing and payment pages. New visits, departments, positions and bank accounts save properly | 2, 5 |
| ✅ One currency on every page, adjustable by the super admin | 3 |
| ✅ Choose SQL Server or PostgreSQL in the settings. Not yet tested on SQL Server | 4 |
| ✅ Different prices per clinic and per patient | 5 |
| ✅ Separate clinics, with patients shared by national code | 6 |
| ✅ Payment and SMS companies, chosen or switched off by the super admin. Not yet tried with real accounts | 7 |
| ✅ Server scripts: publish, backup and checks. Used for the live website | 8 |
| ✅ Clinic sign-up, subscriptions, payment and trials. Automatic database upgrades | 9 |
| ✅ Five reports with Excel and printing, medical history with its forms, staff editing, search, menus and log out | 10 |
| ✅ Moving appointments, calendar, completing visits, real emails and reminders, the clinic's own name in messages | 11 |
| ✅ Each clinic sets what every insurance pays, with exceptions for services | 12 |
| ✅ Patients sign up, sign in and see their records from every clinic | 13 |
| ✅ The new look: designed and approved, and built for signing in, signing up and the patient pages | 13 |

## How the system fits together

### System overview

![System overview: staff and API clients, the application, and the database, files and email it uses](architecture/01-system-overview.svg)

### Website components

![Website components: controllers, the services they call, and the data layer](architecture/02-website-components.svg)

### From booking to payment

![From booking to payment: booking, visit, bill and payment, with the service and table for each](architecture/03-booking-to-payment.svg)
