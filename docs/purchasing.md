# Add stock / vendor purchases

Products navigation now includes Add stock alongside Current stocks, Product list and [Vendors](vendors.md). The owner records supplier purchases through a form, reviews authoritative server totals, then confirms the receipt. Existing branch login, CSRF, local assets, shared dialogs/autocomplete and the established design system are retained.

## Form and workflow

- Existing vendors are searched by name or phone with autocomplete. Contact/GST values are loaded from the selected vendor. A new-vendor option records name, 7–15 digit contact and optional GST identifier with the purchase. Duplicate contacts require selecting the existing vendor; no silent vendor merge or profile overwrite occurs.
- Vendor invoice number and purchase date are required. Purchase date uses the selected branch timezone and cannot be in the future. Invoice numbers are unique per branch/vendor, ignoring surrounding whitespace and case.
- Product autocomplete searches current catalogue names/barcodes. Each row includes catalogue volume/unit, MRP, unit purchase price, lot sale price, fractional quantity, optional expiry/lot identifier and an estimated total. Add/remove multiple rows; 1–100 rows are supported. Pack definition is read from the catalogue, protecting stock history.
- Percentage/fixed discount, explicit tax rate (default 0%), shipping, amount paid, fixed payment modes, noncash payment reference and notes are persisted. Tax applies to discounted products; shipping is added afterward. This is an application calculation rule, not tax advice or a GST configuration engine.
- Review purchase calls a validation/quote API without creating a vendor, document, stock or payment. Confirm & add stock uses the captured payload and a stable request identity. Errors retain entered values; a successful post opens its saved receipt and resets the form.
- Recorded purchases can be searched and paged. View purchase opens the saved receipt, also reachable from a stock movement through `#/workspace/add-stock?purchase=<local ID>`. A browser print action prints the receipt.

## Amount and stock rules

Each line total is quantity × purchase price, rounded to two decimals away from zero. Subtotal is the sum of rounded lines. Discount is applied to subtotal, tax to the remaining product amount, and shipping afterward. Prices, payments and percentages accept two decimals; quantities retain up to twelve. Individual and aggregate document amounts are limited to 1,000,000,000, with range/precision validation before posting.

Amount due = max(total − paid, 0); vendor credit = max(paid − total, 0). Cash/Card/UPI/BankTransfer/Other are record labels and do not initiate an external payment. A reference is required for a positive noncash amount. Amount paid and resulting due/credit are immutable receipt snapshots in this version. There is no later-payment, credit-allocation or consolidated vendor-ledger workflow yet; credit is not automatically consumed by the next purchase.

Confirmation takes the existing serializable branch write lock and atomically saves:

1. The vendor if newly created.
2. A StockPurchase and immutable price/contact/totals snapshots.
3. One StockPurchaseLine and StockLot for each row, with opening/current quantity, cost, sale-price snapshot and expiry.
4. An Inventory purchase credit movement linked to that purchase and lot.

Retrying the same request/payload returns the saved document without adding stock again. Reusing a request with different content or recording the same vendor invoice with another request is rejected. Product/vendor versions, branch access, active status, dates, prices and duplicate invoice checks are revalidated under the write lock. A failure rolls back all writes.

Unknown expiry stays explicitly unknown. Known expiry must be on/after purchase date. Backdated purchases whose goods have since expired appear in Expired stock; those quantities remain excluded from billing. Lot numbers are retained when supplied; a blank gets a stable PUR-<purchase line ID> identifier on posting.

Catalogue MRP and future billing sale price are retained by default. An explicit Update catalogue prices option changes them from this receipt; repeated rows of one product must agree on those master values. Received lots and purchase lines keep their own price snapshots either way. Current stock reports show current catalogue sale price; expired lots show their own sale-price snapshot when available. Native stock migration adds the optional Lot sale price field to retain that distinction.

Issued product bills consume received lots through the existing earliest-expiry allocation; void restores the same lots. Stock history retains purchase credits, bill debits and void credits with links to the appropriate saved document. Purchase date is shown for purchase movements while CreatedAtUtc retains actual posting time.

Posted receipts cannot be edited/deleted through this increment. Purchase returns, supplier corrections, later payments, tax profiles and purchase-history import/export remain separate work. Opening-stock imports stay separate and do not manufacture purchase receipts.

## Persistence and permissions

Both providers add VendorPurchases migrations. ProductVendors has branch/normalized-contact uniqueness. StockPurchases has branch/request and branch/vendor/invoice uniqueness. StockPurchaseLines records product/pack/price/expiry snapshots with stable IDs and positions. StockLots adds PurchaseLineId and optional lot SalePriceMinor; StockMovements adds PurchaseId. Composite branch foreign keys prevent cross-branch document/product/lot links. Existing stock lots, invoices and opening imports remain intact.

All purchase/vendor endpoints require Owner and a selected authorized branch. Operational stock readers still see quantity history, but purchase details are Owner-only. No government identifier validation, supplier communication or real banking action occurs.

| Endpoint | Behavior |
|---|---|
| GET `/api/purchases/vendors?q=&page=&pageSize=` | Active vendor autocomplete |
| GET `/api/purchases/vendors/{id}` | Safe selected-vendor profile/version |
| POST `/api/purchases/quote` | Validate and calculate; no database writes |
| POST `/api/purchases/` | Idempotent atomic receipt/stock posting |
| GET `/api/purchases/?q=&vendorId=&page=&pageSize=` | Branch purchase register |
| GET `/api/purchases/{id}` | Saved immutable receipt/lines/totals |

PurchaseInput contains requestId, lines, invoiceNumber, purchasedOn, vendorId/vendorVersion or new vendorName/vendorPhone/vendorGstNumber, discountKind/value, taxPercent, shipping, amountPaid, paymentMethod/reference, notes and updateProductPrices. Lines contain productId/productVersion, quantity, unitPrice, salePrice, optional mrp/expiresOn/lotNumber. The API reads volume/unit and product names from the catalogue, never client-supplied snapshots.

Local pre-upgrade backup: `App_Data/salon-development.pre-purchases-backup.db`. Review [SQL Server upgrade](schema/purchases-sqlserver.sql) before deployment; live SQL Server execution remains a separate deployment check.

## Verification

Eleven integration tests cover quote isolation, authoritative totals, atomic stock/history, duplicate/replayed invoices, vendor lookup/version/contact, due/credit and payment validation, explicit price updates/lot exports, fractional quantities, invalid/stale input rollback, concurrent submissions, branch/role/CSRF and billing issue/void against received lots. Seven UI tests cover autocomplete, multiple rows, server review/confirm, retained errors/retry keys, receipt deep links and Owner permissions. Final suite/build/migration/API evidence is in verification.md.

Vendor directory management is now implemented in [Vendors](vendors.md). Receipt profiles and Add Stock preselection share stable vendor IDs; posted snapshots remain immutable.
