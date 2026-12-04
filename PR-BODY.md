Release 2.7.2: admins' fame and gold left out of the admin dashboard. Deploys the account server and world server; nobody is disconnected.

## For players

## Details

### Admins' fame and gold left out of the admin dashboard
Fame and gold that admin accounts (the `admin` flag or rank 6) earn or spend, through commands, test Gold Store orders, shops, skins, the Marketplace or the Realm Pass, made the dashboard's economy figures say more about testing than about players.

- **Not logged:** `AdminAnalytics.RecordCurrency` and `RecordGoldItemSpend` read the account's `admin` and `rank` fields and skip admins, so no `admin.economy.*` or `admin.economy.items.*` record is written for them. The Lua scripts that write analytics themselves check the same: the Gold Store's credit and refund (`GoldStore.Credit`, `TakeBack`), a Marketplace sale (`settle`: an admin buyer's spend and an admin seller's earnings each left out, the other side still logged) and buying a listing slot.
- **Not displayed:** the Overview finds the admin accounts (`AdminAnalytics.AdminAccounts`, one batch over `account.1..nextAccId`) and subtracts their own per-account records from the server-wide economy and item-spending totals, so what was logged before this change drops out too. The Gold Store's recent payments list skips admins' orders. Looking up an admin in Players shows no economy or item spending.
- **Also changes:** the weekly reports' fame earned and spent (`DbWeeklyStats`, the Herald) read the same records, so they leave admins out from now on.
- **Kept as they are:** the Gold Store's sales totals (`gold.sales`: orders, gold, money taken), the payment records and log, and a player's order history in Players, since those are payment records.
- Files: `source/Shared/database/AdminAnalytics.cs`, `source/Shared/database/GoldStore.cs`, `source/Shared/database/market/MarketStore.cs`, `source/App/Controllers/AdminDashboardController.cs`, `source/Tests/AdminAnalyticsTests.cs`, `source/Tests/GoldStoreTests.cs`, `source/Tests/MarketStoreTests.cs`, `SETUP-LOCAL.md`.
- Deploys the account server (dashboard, Gold Store) and world server (shops, skins, pass, Marketplace); nobody is disconnected. No Redis migration: old records stay and are left out when read.

## Checks
- `dotnet test source\Tests` for `AdminAnalytics`, `GoldStore`, `MarketStore` and the weekly stats (all pass), including new tests that admins' fame and gold aren't logged (by flag or rank 6), that what admins logged before is subtracted from the totals and item spending, that an admin's Gold Store order and refund leave no analytics, and that a Marketplace sale leaves out only the admin side, as does an admin's slot purchase.
- `dotnet build source\betterSkillys.sln` builds.
