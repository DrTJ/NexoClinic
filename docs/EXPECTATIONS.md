# What the product must do

The owner's expectations, each checked against the code. Started 1 January 2027. More items will be added as they are defined.

**Status:** ☑ done, ◐ partly there, ☐ missing. Checked with pull requests 1 to 5 included.

| # | Expectation | Status today |
| --- | --- | --- |
| 1 | One website serves any number of clinics, each with its own login | Partly there |
| 1a | A patient is registered once for the whole platform; each clinic keeps its own private history | Missing |
| 2 | Clinics have subscriptions | Missing |
| 3 | Clinics show their own brand beside ours, if their plan allows it | Missing |
| 4 | Printed pages and reports carry the clinic's name | Missing |
| 5 | Small offices can join, find other clinics, and send and receive files | Missing |

## 1. Many clinics on one website

Staff open one website, sign in with their own account, and reach their own clinic's dashboard. They only see their own clinic's records.

- ◐ **Clinics and branches.** Both exist, and appointments, visits, bills, employees and departments are linked to them.
- ☐ **Each user belongs to a clinic.** Accounts have no clinic today. Any staff member can pick any branch.
- ☐ **Records are separated.** Only the appointment and bill lists are filtered by branch. Every other page and the API show all clinics together.
- ☐ **Everything that needs an owner has one.** Rooms, services, bank accounts, the waitlist, documents, notifications and the audit log are not linked directly to a clinic.
- ☐ **Roles inside a clinic.** An administrator today manages the whole system. Each clinic needs its own administrator, and only the super admin should see all clinics.
- ☐ **Sign up.** A way to add a clinic together with its first administrator.
- ☐ **Rules that count per clinic.** A staff email or licence number can only be used once in the whole system today. A doctor must be able to work in two clinics.
- ☐ **Proof.** Automated tests that one clinic can never open another clinic's records, files or API data.

## 1a. Patients shared by the platform, history private to each clinic

Decided by the owner. A patient has one registration on the platform. Each clinic has its own history for that patient, and no clinic sees another clinic's history.

**Example.** A patient is registered at clinic A and has a history there. Later they go to clinic B and give their national code. Clinic B sees their basic information, so nobody types it again. It sees nothing about clinic A, and starts its own history.

| Shared, after the national code is given | Private to each clinic |
| --- | --- |
| First and last name | Visits, diagnoses and treatment |
| Address | Appointments and waitlist |
| Contact details | Allergies, medications and family history |
| | Documents and images |
| | Bills, payments and special prices |
| | Notes and the clinic's own patient number |

- ☐ **One registration for each national code.** The code is optional today, is not checked, and can be used twice.
- ☐ **Find by national code.** The full code is needed. Nothing shows for a partial code, a name or a phone number.
- ☐ **Hidden until then.** A clinic's patient list and search only show its own patients.
- ☐ **Add to this clinic.** After the code is found, the patient joins the clinic with an empty history.
- ☐ **Separate history.** The medical history and notes are stored on the patient today, so every clinic would see them. They move to the clinic's own record.
- ☐ **Do not reveal where else they go.** Clinic B is not told that the patient was registered by clinic A.
- ☐ **Protection against guessing.** National codes can be guessed. Limit the number of lookups and log who looked up which code.
- ☐ **Existing patients.** Merge duplicates with the same code, and ask for a code where it is missing.

Still to decide:

- [ ] Insurance, date of birth, gender, father's name and emergency contact: shared or private? Suggested: date of birth, gender and father's name are shared, the rest is private.
- [ ] If clinic B corrects the address, does it change for clinic A too? Suggested: yes, with a log of who changed it.
- [ ] Patients without a national code, such as foreigners and newborns. Suggested: a passport number, or a registration in one clinic only.
- [ ] Is the national code enough, or should the patient also confirm with a code sent to their phone? Suggested: the national code first, and the phone code once SMS works.

## 2. Subscriptions

- ☐ **Plans.** The super admin defines plans: name, price, length, limits and included features.
- ☐ **A plan for each clinic.** Start date, end date and status, with a history of changes.
- ☐ **Features follow the plan.** For example, branding or file sharing is on or off.
- ☐ **Limits follow the plan.** For example, the number of users, branches or storage.
- ☐ **Renewal and expiry.** A warning before the end, then a clear rule for what an expired clinic can still do. It should always be able to read and export its records.
- ☐ **Payment.** Recorded by the super admin, or paid online.

## 3. The clinic's brand

- ☐ **Brand settings.** A page where the clinic sets its display name, logo and main colour.
- ☐ **On the dashboard.** The clinic's brand appears beside ours. Today our name and a sample logo are written into the pages.
- ☐ **In messages.** Emails and notifications use the clinic's name, address and phone. Today these are sample text.
- ☐ **Depends on the plan.** Without this feature, only our brand shows.

## 4. Printed pages and reports

- ☐ **One shared print header** with the clinic's name, logo, address and phone.
- ☐ **Receipts.** The payment receipt prints our name today.
- ☐ **Bills.** There is no print layout for a bill yet.
- ☐ **Reports.** All five fail when opened, and their Excel and PDF export is not built.
- ☐ **Excel and PDF lists.** They have no clinic name. Persian text in PDF files must also be checked.

Question: should every clinic's own name appear on printed pages, with only the logo and colours depending on the plan? That is the suggestion, because a receipt must show who issued it.

## 5. Small offices and sending files

A single practitioner or small office joins the same website, finds other clinics, opens a clinic's details and sends it files such as CT scans. Clinics can send files back.

**Suggested definition:** an *office* is a clinic of a smaller type, with one practitioner and its own login. It uses the same system, with a plan that includes only what it needs. It can become a full clinic later without moving its records.

- ☐ **Office as a type of clinic,** with a simple dashboard: inbox, sent files and the clinic list.
- ☐ **Clinic list.** Search by name, city and service, with a details page. A clinic chooses whether it appears.
- ☐ **Send files.** Choose the clinic, describe the patient, add files and a note.
- ☐ **Receive files.** An inbox with new, opened, accepted and declined, and a notification.
- ☐ **Add to the patient's record.** The receiving clinic finds the patient by national code and files them in its own history.
- ☐ **Replies.** For example, a CT report sent back on the same request.
- ◐ **Medical images.** CT files (DICOM) can be uploaded today, but each file is limited to 10 MB. A CT scan is often hundreds of megabytes, so this needs large uploads that can resume, and more storage.
- ☐ **Privacy.** Only the sender and the receiver can open the files. Record the patient's consent, and keep a log of who opened what.

## Suggested order

1. Separate the clinics (item 1). Everything else depends on it.
2. Subscriptions (item 2).
3. Brand and print header (items 3 and 4), including repairing the reports.
4. Offices and file sending (item 5).

## Decisions needed

- [x] Are patients private to each clinic? Basic information is shared by national code. History is private to each clinic (see 1a).
- [ ] Who adds a new clinic: the super admin, or the clinic itself by signing up? Suggested: the super admin first, sign-up later.
- [ ] How are subscriptions paid? Suggested: recorded by the super admin first, online payment later.
- [ ] Which plans are there, and what does each include?
- [ ] Which health privacy rules apply where the clinics operate?
