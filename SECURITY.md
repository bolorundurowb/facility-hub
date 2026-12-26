# Security policy

## Report a vulnerability

Please do not open a public issue for a security problem.

Send an email to [bolorundurowb@gmail.com](mailto:bolorundurowb@gmail.com) with "Facility Hub security" in the subject. Include:

- a description of the problem and what an attacker could do with it
- the steps to reproduce it
- the commit or version you tested
- a suggested fix, if you have one

Do not include other people's personal data. Test only against your own installation, and allow time for a fix before you share the details publicly.

## Supported versions

Security fixes are made to the latest code only. Older versions do not receive separate fixes.

## Advice for people who host Facility Hub

- Serve the application over HTTPS.
- Use a long, random value for `SECRET`. Anyone who knows it can sign in as any user.
- Set `FRONTEND_URL` to the public address of the web client. The API accepts browser requests from that origin.
- Keep `.env` files and database backups private.
- Do not expose the database to the internet.
- Set `ASPNETCORE_FORWARDEDHEADERS_ENABLED` to `true` only when a reverse proxy is in front of the container.
- Swagger is available only when the application runs in development.
