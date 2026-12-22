<div align="center">

![Hotcakes Commerce](hotcakes-banner.png)

# Your store. Your code. Your server.

**Open-source e-commerce for DNN: a complete store you can run today and extend in C#.**

[![Release](https://img.shields.io/github/v/release/HotcakesCommerce/hotcakes-commerce-core?label=release)](https://github.com/HotcakesCommerce/hotcakes-commerce-core/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
![DNN 9.13](https://img.shields.io/badge/DNN-9.13-blue)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
[![Last commit](https://img.shields.io/github/last-commit/HotcakesCommerce/hotcakes-commerce-core/development)](https://github.com/HotcakesCommerce/hotcakes-commerce-core/commits/development)
[![Sponsor](https://img.shields.io/badge/sponsor-%E2%9D%A4-ea4aaa)](https://github.com/sponsors/UpendoVentures)

**[Download](https://github.com/HotcakesCommerce/hotcakes-commerce-core/releases/latest)** ·
**[Docs](https://runsonupendo.com/docs?category=hotcakes-commerce)** ·
**[Discussions](https://github.com/HotcakesCommerce/hotcakes-commerce-core/discussions)** ·
**[Report a bug](https://github.com/HotcakesCommerce/hotcakes-commerce-core/issues/new/choose)** ·
**[Sponsor](https://github.com/sponsors/UpendoVentures)**

</div>

---

## Why Hotcakes?

- **You own it.** MIT licensed and self-hosted. Your data stays in your SQL Server.
- **It's a whole store.** Catalog, checkout, promotions, tax, and reporting are included.
- **It's built to be extended.** Start from working samples instead of forking the core.
- **It's maintained.** On GitHub since 2017, with [public release notes](https://github.com/HotcakesCommerce/hotcakes-commerce-core/releases) for every version.

## What's in the box

| | |
|---|---|
| **Sell** | Products, variants, bundles, gift cards, file downloads, memberships |
| **Promote** | Promotions, volume discounts, price groups, reward points, affiliates |
| **Get paid** | Stripe, Authorize.Net, PayPal, Moneris, purchase orders, and more |
| **Handle tax** | Native tax schedules, exemption certificates, jurisdiction reports, Avalara |
| **Understand** | Sales, tax, top products, abandoned carts, and payment failure reports |
| **Integrate** | REST API with a typed C# client |

## Install it

**You need:** DNN 9.13 and SQL Server. DNN 10 isn't supported yet; follow [#498](https://github.com/HotcakesCommerce/hotcakes-commerce-core/issues/498).

1. Download the `_Install.zip` file from the [latest release](https://github.com/HotcakesCommerce/hotcakes-commerce-core/releases/latest).
2. In DNN, go to **Settings → Extensions → Install Extension** and upload it.
3. Open the Hotcakes admin and follow the setup wizard.

> **Upgrading?** Back up your database and files, then test on a staging site first.

Stuck? [Ask in Discussions](https://github.com/HotcakesCommerce/hotcakes-commerce-core/discussions). Confusing install steps are bugs too.

## Make it yours

Talk to your store from C#:

```csharp
using Hotcakes.CommerceDTO.v1.Client;

var store = new Api("https://your-store.example", "YOUR-API-KEY");

foreach (var category in store.CategoriesFindAll().Content)
{
    Console.WriteLine(category.Name);
}
```

Or start from a sample:

| I want to... | Start here |
|---|---|
| Redesign the storefront | [MyViewSet](DevSamples/MyViewSet) |
| Add a credit card gateway | [MyCreditCardGateway](DevSamples/MyCreditCardGateway) |
| Add a payment method | [MyPaymentMethod](DevSamples/MyPaymentMethod) |
| Calculate tax my way | [MyTaxProvider](DevSamples/MyTaxProvider) |
| Change order processing | [MyWorkflow](DevSamples/MyWorkflow) |
| Connect another system | [MyIntegration](DevSamples/MyIntegration) |
| Use the REST API | [ApiSample](DevSamples/ApiSample) |

## Build it

```bash
git clone https://github.com/HotcakesCommerce/hotcakes-commerce-core.git
```

Open `Hotcakes.sln` in Visual Studio 2022 with the .NET Framework 4.8 developer pack. Tests that use Microsoft Fakes require Visual Studio Enterprise.

## Help shape it

You don't have to write code to make a difference.

| Time | What you can do |
|---|---|
| **1 minute** | Star the repo so other DNN developers can find it |
| **10 minutes** | [Report a bug](https://github.com/HotcakesCommerce/hotcakes-commerce-core/issues/new/choose) or [suggest a feature](https://github.com/HotcakesCommerce/hotcakes-commerce-core/issues/new/choose) |
| **An hour** | Test the latest release on a staging site and tell us what happened |
| **An afternoon** | Pick up a [help wanted](https://github.com/HotcakesCommerce/hotcakes-commerce-core/issues?q=is%3Aopen+label%3A%22help+wanted%22) issue |

Pull requests target `development`. Read the [contributing guide](.github/CONTRIBUTING.md) and [code of conduct](.github/CODE_OF_CONDUCT.md) first.

**Found a security issue?** Please don't open a public issue. [Contact us privately](https://upendoventures.com/support).

## Keep it going

Does Hotcakes help run your business? Sponsorship pays for the fixes, compatibility work, and releases you rely on.

**[❤ Become a sponsor](https://github.com/sponsors/UpendoVentures)** at any level, or fund a specific [sponsors welcome](https://github.com/HotcakesCommerce/hotcakes-commerce-core/issues?q=is%3Aopen+label%3A%22sponsors+welcome%22) issue.

Need hands-on help? [Commercial support](https://upendoventures.com/support) is available.

---

<div align="center">

Built and maintained by [Upendo Ventures](https://upendoventures.com), [our contributors](https://github.com/HotcakesCommerce/hotcakes-commerce-core/graphs/contributors), and our sponsors, for the [DNN community](https://dnncommunity.org).

[MIT License](LICENSE)

</div>
