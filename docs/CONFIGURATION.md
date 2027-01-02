# Configuration

The app will not start until these two settings exist. Never commit them.

| Setting | Environment variable | Notes |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | SQL Server connection string |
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
| `Email:SmtpHost`, `SmtpPort`, `SmtpUser`, `SmtpPassword`, `FromEmail` | none | Without these, password reset emails are only logged |

## First administrator

On an empty database, open `/Account/Register` to create the first administrator before the
site is public. That person is also the super admin. Registration then closes, and administrators
add users in Role Management.

On an existing database, run `DAL/Scripts/Implementation/18_Currency_Database_Changes.sql`. The end of
that script shows how to make an existing user the super admin.
