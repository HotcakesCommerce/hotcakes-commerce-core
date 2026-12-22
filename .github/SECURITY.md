# Security Policy

Hotcakes Commerce handles orders, customer data, and payments, so we take security reports seriously. Thank you for helping keep stores safe.

## Report a vulnerability

**Please don't open a public issue, discussion, or pull request for a security problem.**

1. [Open a private report on GitHub](https://github.com/HotcakesCommerce/hotcakes-commerce-core/security/advisories/new). Only you and the project maintainers can see it.
2. If you can't use GitHub, [contact Upendo Ventures](https://upendoventures.com/support) and ask for a private way to send your report. Leave the technical details out of that first message.

### What to include

- The Hotcakes Commerce, DNN, and SQL Server versions
- The affected feature, page, or API endpoint
- Steps to reproduce the problem, or a proof of concept
- What an attacker could do, and what access they would need first
- Any workaround you know of

Remove real customer data, payment data, passwords, and API keys from your report.

## What happens next

1. We review the report and may ask you questions.
2. If we confirm the problem, we work on a fix in private.
3. We publish the fix in a release and describe the problem in the release notes or a security advisory.
4. We credit you, unless you prefer to stay anonymous.

Please give us a reasonable chance to release a fix before you share details publicly.

## Supported versions

Security fixes go into the [latest release](https://github.com/HotcakesCommerce/hotcakes-commerce-core/releases/latest). If you run an older version, plan to upgrade to receive them.

## Scope

This policy covers the code in this repository. Please report problems in other software to the people who maintain it:

- **DNN Platform:** follow the [DNN security policy](https://github.com/dnnsoftware/Dnn.Platform/security/policy).
- **Payment, shipping, and tax services:** contact the provider. If the problem is in how Hotcakes Commerce connects to the service, report it to us.

## Testing safely

Test only on a site you own or have permission to test. Don't access other people's data, disrupt a live store, or place fraudulent orders.
