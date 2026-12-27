# AssetX

A B2B marketplace where companies in Egypt buy and sell used business equipment. Sellers list an asset at a fixed price or put it up for auction, and buyers can also post a request and collect quotes.

Built by five trainees as our graduation project in the Digital Egypt Pioneers Initiative (DEPI), .NET Web Development track.

> This is an MVP. Payments are simulated and no real money moves. Companies arrange inspection and delivery themselves.

## What it does

**Fixed price.** A verified company buys a published listing, the listing is reserved and the payment is held until the buyer confirms receipt. If two companies buy the same asset at once, only one purchase goes through.

**Auctions.** Bidders pay a simulated refundable deposit. A background service opens and closes auctions on time, and the winning bid becomes a transaction.

**Requests for quotation.** A buyer describes what they need, sellers send offers before the deadline, and the selected offer becomes a transaction.

**Trust.** Admins verify companies, review listings before they go live and resolve disputes. Companies get in-app notifications at each step.

## Tech stack

| Part | Used |
|---|---|
| Web | ASP.NET Core MVC (.NET 9), Razor views, Bootstrap, jQuery |
| Data | Entity Framework Core 9, SQL Server |
| Sign-in | Cookie authentication, hashed passwords |
| Background jobs | Hosted services that close auctions and requests |

## Run it locally

You need the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and SQL Server.

```bash
git clone https://github.com/7ALEM-5/AssetX-Project.git
cd AssetX-Project
dotnet run --project "AssetX MVC" --launch-profile https
```

Then open https://localhost:7191.

The first run creates the `AssetXDb` database, applies the migrations and adds demo data. The connection string in `AssetX MVC/appsettings.json` points to the default local SQL Server instance (`Server=.`) with Windows authentication. For SQL Server Express, change it to `Server=.\\SQLEXPRESS`.

### Demo accounts

These exist only in your local database. The password for all of them is `AssetX-Demo-2026`.

| Role | Email | Sign in at |
|---|---|---|
| Company | `sales@niletech.test` | `/Account/SignIn` |
| Company | `procurement@cairohub.test` | `/Account/SignIn` |
| Admin | `admin@assetx.test` | `/Admin/Account/SignIn` |

The app does not send real email. After you register a company, the confirmation link appears on the page.

## Project structure

```
AssetX MVC/       Web app: controllers, views, services, admin area, demo data
EFMigrations/     Data layer: entities, configurations, DbContext, migrations
Documentation/    Requirements, UX blueprint, UI designs, presentation
```

## Team

| Member | Built |
|---|---|
| Mohamed Mostafa | Foundation, data layer, accounts and marketplace |
| Mohamed Ashraf | Selling, fixed-price buying and transactions |
| Mohamed Yasser | Auctions, bidding and auction closing |
| Ezz Mohamed | Requests for quotation, offers and buyer dashboard |
| Youssef Moataz | Notifications and admin area |

## Documentation

- [Project documentation](Documentation/AssetX-Project-Documentation%20(1).pdf)
- [UX blueprint](Documentation/AssetX-UX-Blueprint-EN%20(1).pdf)
- [UI designs](Documentation/ASSETX_UI.pdf)
- [Presentation](Documentation/ASSETX%20_Presentation%20.pdf)
