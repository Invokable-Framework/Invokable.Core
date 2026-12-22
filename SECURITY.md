# Security Policy

## Supported versions

The project is in its first public phase; only the latest release line receives security fixes.

| Version | Supported |
| ------- | --------- |
| 0.1.x   | :white_check_mark: |
| < 0.1.0 | :x:                |

## Reporting a vulnerability

Please do **not** report security vulnerabilities through public GitHub issues.

Use GitHub's private vulnerability reporting instead:

1. Open the repository on GitHub.
2. Go to **Security** and choose **Report a vulnerability**.
3. Describe the issue, the affected package and version, and — if possible — provide a minimal reproduction.

You will receive a response within a few days. Once a report is confirmed, we will work on a fix, coordinate the disclosure with you, and credit you in the release notes if you wish.

The `Invokable.WebService` packages expose HTTP endpoints (REST API and dashboard). Reports about authentication, authorization, or injection in these surfaces are especially welcome.
