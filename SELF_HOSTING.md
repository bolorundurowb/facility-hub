# Self-hosting Facility Hub

This note lists the file storage and email providers. For the rest of the setup, start with [Getting started](README.md#getting-started).

The application reads `STORAGE_PROVIDER` and `EMAIL_PROVIDER` when it starts. If a required setting for the active provider is missing, startup fails with a message naming that setting. Settings for unused providers are ignored.

## File storage

| `STORAGE_PROVIDER` | Use it for |
| --- | --- |
| `cloudinary` (default) | The current Cloudinary integration. Existing deployments keep working if `CLOUDINARY_URL` is set. |
| `local` | Files on a mounted volume. Downloads go through the application, so the same sign-in and facility or issue access rules apply. |
| `s3` | AWS S3 or an S3-compatible store such as MinIO, Cloudflare R2, DigitalOcean Spaces or Backblaze B2. |

### Cloudinary

| Variable | Purpose |
| --- | --- |
| `CLOUDINARY_URL` | Cloudinary account URL, in the form `cloudinary://<key>:<secret>@<cloud-name>` |

### Local filesystem

| Variable | Purpose |
| --- | --- |
| `LOCAL_STORAGE_PATH` | Directory that holds the uploaded files. The process must be able to write to it. |

Do not publish this directory as static files. A signed-in owner or manager downloads a facility file from `/api/facilities/{id}/documents/{id}/content`. People who can see an issue download its files from `/api/issues/{id}/documents/{id}/content`. The application checks access first.

### S3-compatible storage

| Variable | Purpose |
| --- | --- |
| `S3_BUCKET` | Bucket name |
| `S3_ACCESS_KEY` | Access key |
| `S3_SECRET_KEY` | Secret key |
| `S3_REGION` | Region. Defaults to `us-east-1`. Use the value your provider expects, such as `auto` for Cloudflare R2. |
| `S3_SERVICE_URL` | Custom endpoint. Leave it empty for AWS S3. |
| `S3_FORCE_PATH_STYLE` | `true` or `false`. Defaults to true when `S3_SERVICE_URL` is set. |

Keep the bucket private. Downloads go through the application in the same way as local files.

Until storage is configured, document uploads fail.

## Email

| `EMAIL_PROVIDER` | Use it for |
| --- | --- |
| `mailgun` (default) | The current Mailgun integration. Existing deployments keep working if `MAILGUN_DOMAIN` and `MAILGUN_API_KEY` are set. |
| `smtp` | Any SMTP server or relay |
| `log` | Local evaluation. Messages are written to the application log and are not sent. |

`SERVICE_EMAIL` is the From address for every provider.

### Mailgun

| Variable | Purpose |
| --- | --- |
| `MAILGUN_DOMAIN` | Mailgun sending domain |
| `MAILGUN_API_KEY` | Mailgun API key |

### SMTP

| Variable | Purpose |
| --- | --- |
| `SMTP_HOST` | Server host name |
| `SMTP_PORT` | Server port. Defaults to `587`. |
| `SMTP_USERNAME` | User name, if the server needs one |
| `SMTP_PASSWORD` | Password, if the server needs one |
| `SMTP_USE_SSL` | Use TLS. Defaults to `true`. |

### Log-only

No extra settings are required beyond `SERVICE_EMAIL`. Use this when you need to copy invitation or password-reset links from the log, or to inspect issue-status emails.

Until email is configured, invitation, password-reset and issue-status emails cannot be sent.
