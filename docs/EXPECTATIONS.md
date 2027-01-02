# What the product must do

The owner's expectations, each checked against the code. Started 1 January 2027. More items will be added as they are defined.

**Status:** ☑ done, ◐ partly there, ☐ missing. Checked with pull requests 1 to 13 included.

| # | Expectation | Status today |
| --- | --- | --- |
| 1 | One website serves any number of clinics, each with its own login | Built |
| 1a | A patient is registered once for the whole platform; each clinic keeps its own private history | Built |
| 1b | Patients and clinics sign up; clinic members are added by their clinic | Clinics built. Patients built on the website, in review (pull request 13) |
| 2 | Clinics choose a subscription, pay, or get a trial | Built |
| 3 | Clinics show their own brand beside ours, if their plan allows it | Missing |
| 4 | Printed pages and reports carry the clinic's name | Reports carry it, in review. The rest is missing |
| 5 | Small offices can join, find other clinics, and send and receive files | Missing |
| 6 | Patients have a mobile app: their history from all clinics, and control over who sees it | Designed |
| 7 | One look for the website, the dashboard and the apps | Designed and approved. Signing in, signing up and the patient pages are built, in review |

## 1. Many clinics on one website

Staff open one website, sign in with their own account, and reach their own clinic's dashboard. They only see their own clinic's records.

- ☑ **Each user belongs to a clinic.** The super admin can move an account, which ends its sign-in at once.
- ☑ **Records are separated** in every page, search, export and the API. The data layer enforces it, so a new page cannot forget it.
- ☑ **Everything that needs an owner has one,** including rooms, services, bank accounts, documents and the audit log.
- ☑ **Roles inside a clinic.** An administrator only manages their own clinic's accounts. The super admin chooses which clinic to work in.
- ☑ **Lists used by every clinic,** such as cities and insurances, are changed by the super admin only.
- ☑ **Insurance shares per clinic.** Each clinic sets what every insurance pays, with exceptions for single services.
- ◐ **Add a clinic.** The super admin adds it with a first branch, then adds its administrator. One form for both is still missing.
- ☑ **Rules that count per clinic.** The same doctor can be registered in two clinics. Each needs a sign-in with its own email.
- ☑ **Pause a clinic.** The super admin can block it at once. Its records are kept.
- ☑ **Proof.** Automated tests try to open and change another clinic's records through pages, forms and the API.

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

- ☑ **One registration for each national code.** The code is checked, and can be used once in each clinic.
- ☑ **Find by national code or passport number.** Nothing shows for a partial number, a name or a phone number.
- ☑ **Hidden until then.** A clinic's patient list and search only show its own patients.
- ☑ **Add to this clinic.** The basic information is filled in, and the patient starts with an empty history.
- ☑ **Separate history.** History, notes and the clinic's patient number belong to the clinic's own record.
- ☑ **Do not reveal where else they go.** Clinic B only learns that the patient is registered on the platform.
- ☑ **Protection against guessing.** 30 lookups an hour for each user and 300 a day for each clinic, all logged.
- ☑ **Corrections reach every clinic,** and each clinic's log shows who made them.
- ◐ **Existing patients.** Correct, unique codes are linked by the upgrade script. Duplicates are not merged yet.

Still to decide:

- [ ] Built as suggested, please confirm: date of birth, gender and father's name are shared. Insurance and emergency contact are private.
- [x] If clinic B corrects the address, it changes for clinic A too, with a log of who changed it.
- [x] Patients without a national code use a passport number, or are registered in one clinic only.
- [ ] Is the national code enough, or should the patient also confirm with a code sent to their phone? Suggested: the national code first, and the phone code once SMS works.

## 1b. Accounts and sign-up

There are two kinds of accounts. Designed for the mobile app in [Figma](https://www.figma.com/design/6oLrHUOPeUQlOUJ9gKG7zy). The website needs the same rules.

| Account | How it starts |
| --- | --- |
| Patient | Signs up alone, free |
| Clinic | Signs up, chooses a plan and pays. The person who signs up becomes the clinic's administrator |
| Clinic member: administrator, doctor, nurse, reception | Cannot sign up. A clinic administrator adds them |

- ◐ **Sign in with Google or with email and password,** for every account. Email and password work. Google is missing.
- ☑ **Patients sign in on the website too,** not only in the app. Decided by the owner. Pull request 13. The app will use the same account.
- ☑ **Patient sign-up.** First name, last name, address, phone number and ID card number. A code is sent to the phone. Pull request 13. Records stay closed until an SMS company is switched on, because the code cannot be sent without one.
- ☑ **Protect the history.** An ID card number alone opens nothing. The patient confirms a phone number with a code, and each clinic says once that this number is the patient's own. If a number changes, each clinic is asked again. The page never says whether somebody else has records. Pull request 13.
- ◐ **Clinic sign-up.** Clinic details and its first administrator, then the plans, then payment. Built on the website. Its email address and phone number are not verified yet.
- ◐ **Clinic members.** An administrator can already add members and other administrators on the website. Invitations by email are missing.

## 2. Subscriptions

**Plans, agreed so far.** Most clinics are a single practitioner with a few services. So plans differ by how many services a clinic can offer and how much file storage it gets. Features are not locked away. Numbers and prices are decided later, once the website and app can be tried.

- ☑ **Plans.** The super admin defines plans: name, price, length and limits. Three examples are included, with made-up prices.
- ☑ **A plan for each clinic.** Start date, end date and status, with a history. Changing a plan does not change what was already bought.
- ☐ **Features on or off.** The system can switch a feature on or off in a plan, but the first plans do not use it.
- ☑ **Limits follow the plan.** The number of active services and the file storage.
- ☑ **Renewal and expiry.** The administrator sees a warning in the last 10 days. An early renewal starts after the current period. After the end, or when the super admin blocks a clinic, it can still read and export its records, but not change them.
- ☑ **Choose at sign-up.** After signing up, the clinic sees every active plan, chooses one, pays and enters.
- ☑ **Blocked until paid.** A clinic that does not pay keeps its account but cannot use the platform.
- ☑ **Trial.** The super admin unblocks a clinic for a number of days they choose. It is blocked again when the trial ends.
- ◐ **Online payment.** The super admin sets up the payment companies and chooses the active one. Zarinpal and Zibal are built, and not yet tried with a real account.
- ☑ **Online payment off.** The super admin can switch it off. Clinics then pay by bank transfer outside the platform, enter its tracking number, and the super admin confirms it.
- ◐ **SMS.** The super admin sets up the SMS companies and chooses the active one, or none. Kavenegar and SMS.ir are built, and not yet tried with a real account.

## 3. The clinic's brand

- ☐ **Brand settings.** A page where the clinic sets its display name, logo and main colour.
- ☐ **On the dashboard.** The clinic's brand appears beside ours. Today our name and a sample logo are written into the pages.
- ☐ **In messages.** Emails and notifications use the clinic's name, address and phone. Today these are sample text.
- ☐ **Depends on the plan.** Without this feature, only our brand shows.

## 4. Printed pages and reports

- ☐ **One shared print header** with the clinic's name, logo, address and phone.
- ☐ **Receipts.** The payment receipt prints our name today.
- ☐ **Bills.** There is no print layout for a bill yet.
- ◐ **Reports.** All five work, with Excel and printing, and carry the clinic's name (pull request 10). The logo, address and phone are missing.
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

## 6. Mobile app for patients

A patient signs in on their phone, sees the clinics they have been to and their history from all of them, and decides which clinic may see what.

**Technology, decided by the owner.** Two native apps: Android in Kotlin with Jetpack Compose, and iPhone in SwiftUI. Both use the same REST API.

### First version

- ☑ **Screens designed in Figma:** 24 screens for patients, clinics and the super admin, five of them also in dark mode. Approved by the owner on 2 January 2027.
- ☐ **Sign up and sign in,** as in 1b. When the phone does not match, the app must use the words of the website, not those in the design: saying that a clinic has another number would tell strangers who is a patient.
- ☐ **My clinics.** Every clinic the patient has been to.
- ☐ **My history.** Visits, files, medications and allergies from all clinics, in one timeline. Each entry shows its clinic.
- ☐ **Requests.** A clinic asks to see the history. The patient sees who asks and why, and approves or rejects.
- ☐ **Share without a request.** The patient picks a clinic and shares with it.
- ☐ **Stop sharing** at any time, and see who has access and who opened what.

### In the clinic's website

- ☐ **Ask for history.** A button on the patient's page sends the request, and shows its state.
- ☐ **Shared history.** After approval, the clinic can read the other clinics' history but not change it. Until then it sees nothing, not even that there is any.

### In the API

- ☐ **Patient accounts,** separate from staff accounts, linked to the one platform registration (1a).
- ☐ **Endpoints** for sign in, clinics, history, files, requests and shares. Each only ever returns the patient's own data.
- ☐ **Notifications** to the phone when a request arrives.

### Decisions needed for the app

- [ ] Does sharing include everything, or can the patient choose, such as files but not notes? Suggested: everything first, choices later.
- [ ] How long does access last? Suggested: the patient picks one visit, 30 days or until stopped.
- [ ] Can patients read the doctor's private notes? Built on the website as suggested, please confirm: no, only diagnosis, treatment, prescription, medications, allergies and files. Files that a clinic marked as confidential are only counted.
- [x] Which SMS provider? The super admin chooses it. An account at one of them is needed before patients can sign up.
- [ ] Apple usually asks for another private sign-in, such as Sign in with Apple, when an app offers Google. Add it on iPhone?
- [x] Clinics pay for their subscription on the website only, not in the mobile app.
- [ ] Parents and children: can one person manage a child's record? Today each account is for one person. A parent can open one for a child, if the clinic has the parent's number.
- [ ] App name, languages and store accounts.

## 7. One look for everything

Decided by the owner on 2 January 2027: the look and colors of NexoDesk design D. Everything is in [Figma](https://www.figma.com/design/6oLrHUOPeUQlOUJ9gKG7zy). Each soft color has one meaning: pink is the patient, blue the clinic, yellow a permission or something that waits for an answer.

- ☑ **Designed:** the landing page for computer and phone, the patient pages, five dashboard pages and the app. Approved by the owner.
- ☑ **Signing in, signing up and the patient pages** on the website, also for phones and in dark mode. Pull request 13.
- ☐ **Landing page.** The website still opens with the old page, and only after signing in.
- ☐ **Dashboard,** with a shorter menu in groups.

## Suggested order

1. Separate the clinics (items 1 and 1a). Built, pull request 6.
2. Clinic sign-up, subscriptions, payment and trials (items 1b and 2). Built on the website, pull request 9.
3. Brand and print header (items 3 and 4), with the reports already repaired.
4. Patient accounts on the website. Built, pull request 13. Then history requests, and both in the API (item 6).
5. The Android and iPhone apps (item 6).
6. Offices and file sending (item 5).

## Decisions needed

- [x] Are patients private to each clinic? Basic information is shared by national code. History is private to each clinic (see 1a).
- [x] Who adds a new clinic? The super admin today. Clinics will also sign up alone.
- [x] How are subscriptions paid? Online at sign-up. The super admin can also give a trial.
- [x] Which payment gateway? The super admin chooses it, or switches online payment off.
- [ ] How many services and how much storage does each plan include, and what does it cost? Decided later. The super admin can change it at any time.
- [x] Should an expired clinic still be able to read and export its records? Yes, without changing anything.
- [ ] Which health privacy rules apply where the clinics operate?
