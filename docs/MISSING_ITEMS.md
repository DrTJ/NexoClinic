# Project status and missing items

Last updated 2 January 2027. The checklist assumes the pull requests below are merged. Found by opening every page of the
running app with sample data, in memory and on PostgreSQL, and by checking the code. SQL Server itself was not used.

The larger product goals, such as many clinics, subscriptions and file sharing, are in
[EXPECTATIONS.md](EXPECTATIONS.md).

## Status of current work

| Work | Status | Pull request |
| --- | --- | --- |
| Access control and core repairs | Ready for review | 1 |
| Billing and payment pages | Ready for review | 2 |
| Adjustable currency, set by the super admin | Ready for review | 3 |
| Choose SQL Server or PostgreSQL from the settings, by the super admin | Ready for review, not yet tested on SQL Server | 4 |
| Different prices per clinic and per patient, set by the super admin | Ready for review | 5 |
| Separate clinics, with patients shared by national code | Ready for review, upgrade script not yet run on SQL Server | 6 |
| Payment and SMS companies, chosen or switched off by the super admin | Ready for review, not yet tried with real accounts | 7 |
| Server scripts from TuTurno: deploy, backup and checks | Ready for review, not yet run on a real server | 8 |
| Mobile apps (Android and iPhone) | [Screens designed in Figma](https://www.figma.com/design/6oLrHUOPeUQlOUJ9gKG7zy), waiting for review | |
| Clinic sign-up, subscriptions, payment and trials | Ready for review, not yet tried with a real payment or on SQL Server | 9 |
| Automatic upgrades of the PostgreSQL database | Ready for review | 9 |

## How the system fits together

### System overview

![System overview: staff and API clients, the application, and the database, files and email it uses](architecture/01-system-overview.svg)

### Website components

![Website components: controllers, the services they call, and the data layer](architecture/02-website-components.svg)

### From booking to payment

![From booking to payment: booking, visit, bill and payment, with the service and table for each](architecture/03-booking-to-payment.svg)

## Pages that fail or do not exist

- [ ] Reports: financial, appointments, employee productivity, service performance and patient statistics all fail. Their result types are not registered in `ClinicDataContext`.
- [ ] Patient medical history page, which needs the missing `_AllergiesPartial` view.
- [ ] Forms to add and edit allergies, medications and family history.
- [ ] Reschedule an appointment, and the weekly calendar.
- [ ] Add a patient to the waitlist, waitlist details and waitlist statistics.
- [ ] Dashboard daily schedule: patient search and save call actions that do not exist.
- [ ] Add, view and edit a clinic branch. The views exist, but the controller actions do not.
- [ ] Document details and preview.
- [ ] Notification templates: add, edit, view and delete. Notification log details.
- [ ] Audit trail for one record, and audit statistics.
- [ ] Confirmation page for deleting a role.

## Forms that do not save properly

- [ ] Employees and departments cannot be edited: the form's ID is dropped, so the page returns "not found".
- [x] Editing a city, state, clinic, position and other lists no longer clears the creation date (pull request 6).
- [ ] Editing an appointment status clears its English name.
- [x] New visits, and more than one new department, position or bank account (pull request 5).

## Dashboard header

- [ ] The log out, profile and settings links do nothing.
- [ ] The doctor's name, today's appointments, notifications and counters are fixed sample text.

## Features to finish

- [x] Send real SMS through the company the super admin chooses (pull request 7).
- [ ] Send real email notifications. They are only logged today, but marked as sent.
- [ ] Send appointment reminders for upcoming appointments. The job only looks at completed ones.
- [ ] Excel and PDF export of reports.
- [ ] Real insurance rules. Coverage is a fixed 50, 70 or 90 percent.
- [ ] Limit each user to their own branches.
- [x] One currency on every page, adjustable by the super admin (pull request 3).
- [ ] Check existing prices: any that were typed in as rial now read ten times too high.
- [x] Different prices per clinic and per patient (pull request 5).
- [ ] Mark a planned visit as completed. Visits dated in the future cannot be billed until there is a button for it.
- [x] Save more than one patient without an email (pull request 6).
- [x] Let the super admin choose SQL Server or PostgreSQL for this server (pull request 4).
- [ ] Test the copy from SQL Server to PostgreSQL on a test database.
- [ ] Clinic address and phone in messages are placeholders.
- [ ] Decide on tables that no page uses: salary payments, recurring availability, no-show reasons, cancellation reasons and notification preferences.
- [ ] Decide whether patients get their own login. The role exists, but there are no pages for it.

## Before launch

- [ ] Test everything against a copy of SQL Server.
- [x] Global search and the appointment delete page, which failed on real databases (pull request 4).
- [ ] Save every change to the audit log. The last change in a request can be lost.
- [ ] Automatic upgrades for PostgreSQL. Until then, a deploy stops when a new version needs new tables or columns.
- [ ] Add the DNS record for `clinic.nexolyne.com`, then try the server scripts on the real server (pull request 8).
- [ ] Run upgrade scripts 18 to 22 on a copy of the SQL Server database, after a backup.
- [ ] Repair or replace `RoyaClinic.Website.Tests`, which does not compile.
- [ ] Database migrations instead of hand-run scripts.
- [ ] Automated builds, health checks, error monitoring and tested backups.
- [ ] Limit repeated API login attempts.
- [ ] Upgrade from .NET 9 to .NET 10.
- [ ] Host scripts, styles and icons locally instead of loading them from other sites.
