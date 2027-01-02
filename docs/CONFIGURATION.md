# Configuration

The app needs these two settings to start. Never commit them.

| Setting | Environment variable | Notes |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | Connection string of the first database |
| `Jwt:Key` | `Jwt__Key` | Signs API tokens. At least 32 random bytes, different in every environment |

## On a developer machine

```
cd Website
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your local database>"
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
```

User secrets are only read when `ASPNETCORE_ENVIRONMENT` is `Development`.

## On a server

Set the two environment variables in the hosting control panel, and make sure
`ASPNETCORE_ENVIRONMENT` is `Production` or not set.

## Optional settings

| Setting | Default | Notes |
| --- | --- | --- |
| `FileStorage:LocalPath` | `App_Data/documents` | Patient files. Must be outside `wwwroot`, and must be backed up |
| `Email:SmtpHost`, `SmtpPort`, `SmtpUser`, `SmtpPassword`, `FromEmail` | none | Needed for emails to patients and password resets. Ports 465 and 587 both work |
| `ReverseProxy:Enabled` | `false` | Set to `true` behind nginx, when nothing else can reach the app. See [DEPLOYMENT.md](DEPLOYMENT.md) |
| `Database:Provider` | `SqlServer` | Type of the database above: `SqlServer` or `PostgreSql` |
| `Database:SettingsPath` | `App_Data/database` | Where the super admin's database choice and its keys are kept |

## Choosing the database

A super admin can add SQL Server and PostgreSQL connections under "پایگاه داده", prepare an empty
one, and switch to it. The choice applies to this server only and needs no restart.

- Keep `App_Data/database` when you deploy, and include it in backups. It holds the choice and the
  keys that decrypt it. Anyone who can read the whole folder can read the saved passwords.
- If the chosen database is lost and nobody can sign in, delete
  `App_Data/database/connections.json`. The app then uses the database from the settings above.
- PostgreSQL needs version 13 or newer, and a user that may create the `citext` extension.
- SQL views are only created by the SQL Server scripts. The app does not need them.

## First administrator

On an empty database, open `/Account/Register` to create the first administrator before the
site is public. That person is also the super admin. Registration then closes, and administrators
add users in Role Management.

On an existing database, run `DAL/Scripts/Implementation/18_Currency_Database_Changes.sql`. The end of
that script shows how to make an existing user the super admin.

## Many clinics

- Every account works in one clinic and only sees that clinic's records. The super admin adds clinics and chooses which one
  to work in on the Clinics page, and moves accounts between clinics on the user's edit page.
- `ClinicDataContext` applies this to every query and every save. A new table that belongs to a clinic implements
  `IClinicOwned`. `IgnoreQueryFilters` skips the protection, so do not use it in pages.
- Cities, insurances and the other shared lists are changed by the super admin only.
- An existing SQL Server database needs script 21 first. Make a backup before running it. It stops without changes if more
  than one clinic already has records.
- Basic patient information is shared by national code or passport number. Lookups are logged in `PersonLookups` and limited
  to 30 an hour for each user and 300 a day for each clinic.

## Payment and SMS companies

- The super admin sets them up under "درگاه پرداخت و پیامک". One payment company and one SMS company can be in use, or none.
- Existing SQL Server databases need script 22.
- The companies' keys are encrypted with the key files in the database settings folder. If the site moves to another server
  without those files, enter the keys again.
- To add a company, implement `IPaymentGateway` or `ISmsGateway` and register it in `Program.cs`.
- Behind a proxy, the site must know its public https address, because payers return to it.

## Subscriptions

- The super admin defines the plans under "طرح‌های اشتراک": price, length, number of active services and file storage. The
  three plans that come with the app are examples. Changing a plan never changes what a clinic has already bought.
- Anybody can sign up a clinic at `/ClinicSignup`, at most 10 tries an hour from one address. It is blocked until it pays or the
  super admin gives it a trial. The first account of a new installation must be the super admin, so sign-up opens after that.
- If a payment company is in use, clinics pay online. If not, they enter the details of their bank transfer, and the super
  admin confirms it under "اشتراک کلینیک‌ها".
- A clinic that never had a subscription only reaches the subscription page. After a subscription ends, or the super admin
  blocks it, the clinic can still read and export its records, but not change them. The API answers 402 to refused calls.
- This means that a GET action must not change records. Mark a POST action that only reads with `[ReadsOnly]`, and a page that
  must work without any subscription with `[AllowWithoutSubscription]`.
- Clinics that exist before the upgrade get a subscription without an end, so nobody is blocked by it.
- Existing SQL Server databases need script 23.

## Messages and reminders

- Each clinic chooses under "اعلان‌ها" how many hours before an appointment its patients are reminded, and whether overdue bills
  are too. Appointment reminders start at 24 hours, and payment reminders are off at first.
- A reminder is one message: an SMS if a company is in use and the patient has a mobile number, otherwise an email. Messages go
  out between 8 and 21, every 15 minutes, in the time zone of the server (`TZ`).
- A message is only marked as sent if the company or mail server accepted it. Failed ones show the reason and can be sent again.
- The super admin edits the texts. A line whose value is empty, such as a missing phone number, is left out.
- Existing SQL Server databases need script 24.

## Insurance shares

- Each clinic enters under "سهم بیمه‌ها" what percentage each insurance pays, and exceptions for single services. An insurance
  without a percentage pays nothing. Supplementary insurance pays from what the basic insurance leaves.
- The super admin keeps the lists of basic and supplementary insurances. Supplementary ones have their own page.
- Changing a percentage does not change existing bills. The share can be corrected on each bill.
- Existing SQL Server databases need script 25.
