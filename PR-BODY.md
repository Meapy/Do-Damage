Release 2.7.2: admins' gold left out of the admin dashboard. Deploys the account server and world server; nobody is disconnected.

## For players

## Details

### Admins' gold left out of the admin dashboard
Gold that admin accounts (the `admin` flag or rank 6) earn or spend, through commands, test Gold Store orders, shops, skins or the Realm Pass, made the dashboard's economy figures say more about testing than about players.

- **Not logged:** `AdminAnalytics.RecordCurrency` (gold only) and `RecordGoldItemSpend` read the account's `admin` and `rank` fields and skip admins, so no `admin.economy.*` or `admin.economy.items.*` record is written for them. The Gold Store's credit and refund scripts (`GoldStore.Credit`, `TakeBack`) do the same check in Lua. Admins' fame is still logged, as before.
- **Not displayed:** the Overview finds the admin accounts (`AdminAnalytics.AdminAccounts`, one batch over `account.1..nextAccId`) and subtracts their own per-account gold records from the server-wide economy and item-spending totals, so gold logged before this change drops out too. The Gold Store's recent payments list skips admins' orders. Looking up an admin in Players shows no gold economy or item spending.
- **Kept as they are:** the Gold Store's sales totals (`gold.sales`: orders, gold, money taken), the payment records and log, and a player's order history in Players, since those are payment records.
- Files: `source/Shared/database/AdminAnalytics.cs`, `source/Shared/database/GoldStore.cs`, `source/App/Controllers/AdminDashboardController.cs`, `source/Tests/AdminAnalyticsTests.cs`, `source/Tests/GoldStoreTests.cs`, `SETUP-LOCAL.md`.
- Deploys the account server (dashboard, Gold Store) and world server (shop, skin and pass gold); nobody is disconnected. No Redis migration: old records stay and are left out when read.

## Checks
- `dotnet test source\Tests` for `AdminAnalytics`, `GoldStore` and `MarketStore` (36 pass), including new tests that admins' gold isn't logged (flag or rank 6, fame still logged), that older admin gold is subtracted from the totals and item spending, and that an admin's Gold Store order and refund leave no analytics.
- `dotnet build source\betterSkillys.sln` builds.
