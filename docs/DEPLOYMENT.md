# Deploying to a server

The scripts in `Scripts/` come from TuTurno and are adapted to Nexo Clinic. They publish the website to a Fedora server with
Docker, PostgreSQL 16 and nginx. Nexo Clinic, TuTurno and Amiguito can share one server: the ports differ.

These scripts use **PostgreSQL**. They do not move an existing SQL Server database. To do that, first deploy an empty site, then
copy the data from the old site's "پایگاه داده" page.

## The first time

1. On your computer: `cp Scripts/config/deploy.env.example Scripts/config/deploy.env`, and fill in the server's
   address and a database password (`openssl rand -hex 24`). This file is never committed.
2. In the DNS settings of `nexolyne.com`, add an `A` record named `clinic` with the server's IP address. The other records,
   and the main website, stay as they are.
3. `bash Scripts/deploy-from-local.sh --setup --tls`
4. **Open `https://clinic.nexolyne.com/Account/Register` at once.** The first person to register becomes the super admin.
5. On the server: `sudo bash /opt/nexoclinic/Scripts/backup.sh --schedule`, and copy the password from
   `/etc/nexoclinic/backup.password` to your password manager. Without it, no backup can be opened.

## Later

| Task | Command, on your computer |
| --- | --- |
| Check before a release | `bash Scripts/check-before-merge.sh --with-database` |
| Publish a new version | `bash Scripts/deploy-from-local.sh --skip-db` |
| Copy the newest backup here and prove that it works | `bash Scripts/fetch-backups.sh --prove` |
| See who can sign in | `bash Scripts/list-users-from-local.sh` |
| Measure the speed of a test copy | `bash Scripts/load-test.sh https://test.example.com` |

On the server: `check-ports.sh`, `backup.sh`, `update.sh`, and `06-configure-nginx.sh --tls`.

## What a deploy does

It builds the new version, makes a backup and checks the database while the old version keeps running. Only then does it replace
the site. If the new version does not answer within 2 minutes, the old one comes back.

**When tables change:** the deploy upgrades the PostgreSQL database by itself, right after the backup. If an upgrade fails, nothing
changes and the old version keeps running. Each change of the tables needs a file in
`Website/Services/Databases/PostgreSql`, with the same number as the SQL Server script. A test checks that both exist.

## Settings on the server

`/etc/nexoclinic/env` holds the app's settings, such as email and the time zone. After changing it, run
`sudo bash /opt/nexoclinic/Scripts/update.sh`.
