# Project status and missing items

Last updated 2 January 2027. Pull requests 1 to 12 are merged into main, and 13 waits for review. The website is live at clinic.nexolyne.com, and shows merged work after the next deploy. Found by opening every page of the
running app with sample data, in memory and on PostgreSQL, and by checking the code. SQL Server itself was not used.

The larger product goals, such as many clinics, subscriptions and file sharing, are in
[EXPECTATIONS.md](EXPECTATIONS.md).

## Status of current work

| Work | Status | Pull request |
| --- | --- | --- |
| Access control and core repairs | In main | 1 |
| Billing and payment pages | In main | 2 |
| Adjustable currency, set by the super admin | In main | 3 |
| Choose SQL Server or PostgreSQL from the settings, by the super admin | In main, not yet tested on SQL Server | 4 |
| Different prices per clinic and per patient, set by the super admin | In main | 5 |
| Separate clinics, with patients shared by national code | In main, upgrade script not yet run on SQL Server | 6 |
| Payment and SMS companies, chosen or switched off by the super admin | In main, not yet tried with real accounts | 7 |
| Server scripts from TuTurno: deploy, backup and checks | In main, used for the live website | 8 |
| Mobile apps (Android and iPhone) | [Designed in Figma](https://www.figma.com/design/6oLrHUOPeUQlOUJ9gKG7zy) and approved. Not built yet | |
| Clinic sign-up, subscriptions, payment and trials | In main, not yet tried with a real payment or on SQL Server | 9 |
| Automatic upgrades of the PostgreSQL database | In main | 9 |
| Reports, medical history, staff editing, menus and log out | In main, not yet tested on SQL Server | 10 |
| Moving appointments, calendar, completing visits, real emails and reminders | In main, not yet tried with a real mail or SMS account | 11 |
| Each clinic sets what every insurance pays | In main, not yet tested on SQL Server | 12 |
| Patients sign up, sign in and see their records from every clinic | In review. Not yet tried with a real SMS account or on SQL Server | 13 |
| The new look, from NexoDesk design D | Designed and approved. Signing in, signing up and the patient pages are in review. The landing page and the dashboard are not built yet | 13 |

## How the system fits together

### System overview

![System overview: staff and API clients, the application, and the database, files and email it uses](architecture/01-system-overview.svg)

### Website components

![Website components: controllers, the services they call, and the data layer](architecture/02-website-components.svg)

### From booking to payment

![From booking to payment: booking, visit, bill and payment, with the service and table for each](architecture/03-booking-to-payment.svg)

## Pages that fail or do not exist

- [x] Reports: financial, appointments, employees, services and patients (pull request 10).
- [x] Patient medical history page (pull request 10).
- [x] Forms to add and edit allergies, medications and family history (pull request 10).
- [x] Menus, tabs and delete dialogs, which did nothing on most pages (pull request 10).
- [x] Search page (pull request 10). Saved filters never worked and were taken off the page.
- [x] Reschedule an appointment, and the weekly calendar (pull request 11).
- [ ] Add a patient to the waitlist, waitlist details and waitlist statistics.
- [ ] Dashboard daily schedule: patient search and save call actions that do not exist.
- [ ] Add, view and edit a clinic branch. The views exist, but the controller actions do not.
- [ ] Document details and preview.
- [x] Edit the texts of messages, and message details (pull request 11). Adding and deleting texts was dropped, because nothing would use a new one.
- [ ] Audit trail for one record, and audit statistics.
- [ ] Confirmation page for deleting a role.

## Forms that do not save properly

- [x] Employees and departments can be edited, and employees added in every clinic (pull request 10).
- [x] Editing a city, state, clinic, position and other lists no longer clears the creation date (pull request 6).
- [ ] Editing an appointment status clears its English name.
- [x] New visits, and more than one new department, position or bank account (pull request 5).

## Dashboard header

- [x] Log out, and a page to change your own password (pull request 10).
- [x] Real name and today's appointments instead of sample text (pull request 10).
- [ ] Our name, logo and copyright line are fixed text. This comes with the new look and the clinic's brand.

## Features to finish

- [x] Send real SMS through the company the super admin chooses (pull request 7).
- [x] Send real emails (pull request 11). Needs the mail settings on the server.
- [x] Appointment reminders, and payment reminders if a clinic wants them (pull request 11).
- [x] Excel file and printing, also as PDF, for every report (pull request 10).
- [x] Real insurance rules: each clinic sets a percentage for each insurance, with exceptions for services (pull request 12). Each clinic must enter its percentages, because insurances without one pay nothing.
- [x] The patient form offers the right list of supplementary insurances (pull request 12).
- [ ] After the next deploy, check patients whose supplementary insurance was chosen on the old form. It may be a different company.
- [ ] Limit each user to their own branches.
- [x] One currency on every page, adjustable by the super admin (pull request 3).
- [ ] Check existing prices: any that were typed in as rial now read ten times too high.
- [x] Different prices per clinic and per patient (pull request 5).
- [x] Mark a planned visit as completed, so that it can be billed (pull request 11).
- [x] One appointment can no longer be billed twice (pull request 11).
- [x] Save more than one patient without an email (pull request 6).
- [x] Let the super admin choose SQL Server or PostgreSQL for this server (pull request 4).
- [ ] Test the copy from SQL Server to PostgreSQL on a test database.
- [x] Each clinic's own name, address and phone in messages (pull request 11).
- [ ] Decide on tables that no page uses: salary payments, recurring availability, no-show reasons, cancellation reasons and notification preferences.
- [x] Decide whether patients get their own login. Yes, on the website too.
- [x] Build the pages where patients sign up, sign in and see their history (pull request 13).
- [ ] Switch on an SMS company. Without one, patients can sign up but not open their records.
- [ ] Each clinic says once for each existing patient that the phone number is the patient's own. It is one click on the patient's page, and until then that patient cannot see the clinic's records.
- [ ] The landing page and the dashboard in the new look.

## Before launch

- [ ] Test everything against a copy of SQL Server.
- [x] Global search and the appointment delete page, which failed on real databases (pull request 4).
- [ ] Save every change to the audit log. The last change in a request can be lost.
- [x] Automatic upgrades for PostgreSQL (pull request 9).
- [x] Address `clinic.nexolyne.com` and the first publish to the real server.
- [ ] Run upgrade scripts 18 to 26 on a copy of the SQL Server database, after a backup.
- [ ] Repair or replace `RoyaClinic.Website.Tests`, which does not compile.
- [ ] Database migrations instead of hand-run scripts.
- [ ] Automated builds, health checks, error monitoring and tested backups.
- [ ] Limit repeated API login attempts.
- [ ] Upgrade from .NET 9 to .NET 10.
- [ ] Host scripts, styles and icons locally instead of loading them from other sites. The sign-in, sign-up and patient pages already do (pull request 13).
