# Changelog

## Unreleased

## 1.0.0 (2026-12-17)

- First stable release. From 1.0.0, a breaking change needs a new major version (README: versioning).
- On .NET Standard 2.0 (.NET Framework), the package depends on System.Text.Json and Microsoft.Bcl.AsyncInterfaces 10.0.16, which fix CVE-2026-128145 (GHSA-jhxf-6qff-p2jg), a denial of service in System.Text.Json 10.0.0 to 10.0.15. .NET 8 and later use the runtime's own System.Text.Json; update the .NET runtime there.
- **Breaking:** `WebhookEventTypes.RequestOutcomeResolved` (`request.outcome_resolved`) is removed; the event could not fire. Remove it from webhook subscriptions.
- **Breaking:** `Request.Recovered` and `Request.RecoveredObjectId`, `RecoveredObjectId` on batch results and `ResultUnavailableException.RecoveredObjectId` are removed. They were always `false` and `null`. `ResultUnavailableException` is still raised for `500 INTERNAL_ERROR` with `details.reason` `result_unavailable`, and no longer for a succeeded request without a result.
- **Breaking:** the waiting reason and diagnosis cause `write_recovery_pending` is renamed `earlier_write_unknown`.
- **Breaking:** the error code `QBD_COMPANY_FILE_MISMATCH` is removed; it was never returned. A different company file is `QBD_WRONG_COMPANY_FILE_OPEN`.
- Operations document error codes they could already return: `QBD_TRANSIENT_ERROR`, `QBD_REQUEST_NOT_PROCESSED`, `QBD_RESPONSE_UNREADABLE`, `REQUEST_CANCELED`, and `QBD_SALES_TAX_THROUGH_DATE_TOO_EARLY` on creating a sales tax payment check.
- Bill or receive part of a purchase order: set `PurchaseItemLines` on `BillCreateInput` or `ItemReceiptCreateInput` to a list that mixes `PurchaseItemLineCreateInput` (with `LinkToTransactionLine`) and `ItemLineCreateInput` items, and read it back the same way; `ItemLines` throws on read once the list holds a linked line. `IsSet` and `Unset` take either property name. Existing code is unchanged.
- README: since 2026-12-17, with this release, `/v1` changes are additive only, whatever the client or SDK version.
- `RequestPendingException` messages say "The SDK did not return a final result for request {id}" and add the last observed status only when the SDK saw one. They no longer suggest resending or blame a timeout: check the request by ID or wait for a subscribed webhook, and do not resend a pending write. The `IdempotencyKey` docs and the README no longer suggest resending a pending or unknown write. Write descriptions and the README say to save one `IdempotencyKey` per write and reuse it only for an allowed retry within seven days (the SDK generates a key per call otherwise). README: the key-access sentence is corrected, and the Conductor porting section is scoped to what its examples show.
- `OutcomeUnknownException` says not to resend a pending or unknown write: check the request by ID and, for an unknown outcome, verify the change in QuickBooks. `TimeoutError` carries `details.diagnosis` only when available. README: a webhook reports a request's status (retrieve the request for its result).

## 0.12.5 (2026-12-08)

- Released in lockstep with the other Desktop Accounting API packages; no entries for this package.

## 0.12.4 (2026-12-08)

- Released in lockstep with the other Desktop Accounting API packages; no entries for this package.

## 0.12.3 (2026-12-02)

- Documentation only, no behavior change: the auth session descriptions of the link expiry and the expiry time say that opening a setup link keeps it usable for at least 24 hours, so a setup in progress does not expire. See the API changelog.

## 0.12.2 (2026-11-24)

- Documentation only, no behavior change: the README's invoice samples that queue a request or show a pending write now send `TransactionDate`, which the sample company needs on its first invoice.

## 0.12.1 (2026-11-21)

- Documentation and error text, no behavior change: on every QuickBooks list, the descriptions of `updatedAfter` and `updatedBefore` (1970-01-02 to 2037-12-31), `transactionDateFrom` (up to 2037-12-31) and `transactionDateTo` (from 1970-01-01) state these limits and that the start must not be after the end. A date filter QuickBooks Desktop refuses (status 3020 or 3030) still returns `422 QBD_REQUEST_ERROR`. When the filters sent explain the refusal, the message names the filter and its limit, `param` names the filter and `details.reason` is `date_range_inverted` or `date_out_of_range`; otherwise the message is QuickBooks' own, with `details.reason` `date_filter_rejected` when one of these filters was sent. See the API changelog.

## 0.12.0 (2026-11-21)

- `IntegrationConnection` (in `EndUser.IntegrationConnections`) and `EndUserConnection` (from `client.EndUsers.RetrieveConnectionAsync()` and the disable and enable calls) have `Simulated` (`bool`): `true` for the hosted sample company, which answers from recordings of real QuickBooks Desktop; `false` for a company file connected through the Web Connector.
- New error code `SAMPLE_COMPANY_UNSUPPORTED` (422, not retryable, outcome `not_applied`), thrown as `InvalidRequestException`: the sample company has no recorded answer for this request. `details.reason` says why, `details.element` names the qbXML element, and `details.detail` says what works, when the request has a working alternative. The message often says what works. Nothing changes. Do not retry it.
- Documentation corrections, no behavior change: on `Bill`, `OpenAmount` is the vendor's open balance as QuickBooks returns it (the same on every bill from that vendor), and `AmountDue` is the bill's total, which stays the same as payments are applied (`IsPaid` says whether it is paid). On customers, vendors, accounts and items, `UpdatedAfter` and `UpdatedBefore` match a record when its last edit or its last change falls in the range, so `UpdatedBefore` can return records whose `UpdatedAt` is later; on inventory items QuickBooks compares the last edit only, so a quantity-on-hand change from a posted transaction does not match `UpdatedAfter`.

## 0.11.1 (2026-11-17)

- No change to the package. The release workflow keeps waiting for nuget.org when a check fails with a network error or a 5xx answer, until its 45-minute limit. One such failure stopped the 0.11.0 release run.

## 0.11.0 (2026-11-10)

- A write whose outcome was unknown and that the platform later recovered (request `succeeded`, `outcome` `applied`, `recovered: true`, `result` null, `RecoveredObjectId` set) throws the new `ResultUnavailableException` from `RequestHandle<T>.WaitAsync()`, `RequestHandle<T>.ResultAsync()` and the long poll after `504 QBD_REQUEST_TIMEOUT`. They threw a plain `DaapiException` ("succeeded without a result"). It derives from `InternalException`, which is no longer sealed, and carries `RequestId`, `Outcome` `applied`, `Retryable` false and `RecoveredObjectId`; retrieve the object by that ID and do not send the write again. This holds also when the result is past retention (`resultExpired` true).
- `500 INTERNAL_ERROR` with `details.reason` `result_unavailable` (the result is no longer available) throws `ResultUnavailableException` (`RecoveredObjectId` null) and is never retried, even when `Daapi-Should-Retry` says true. For a write that was applied (`outcome: applied`), never send it again and read the object instead; for a read (`outcome: not_applicable`), it is safe to send the read again.
- `PriceLevelListParams.ItemId` is an alias of `ItemIds` with Conductor's name for this filter, so Conductor code ports unchanged. Both take one item ID; setting both to different values returns `400 INVALID_PARAMETER`. `BatchPriceLevelListInputQuery.ItemId` is the same for batch members.

## 0.10.0 (2026-10-27)

- The request resource (`RecoveredObjectId` (`string?`, wire name `recoveredObjectId`)) names the object a write created or changed when the platform recovered that write after a lost acknowledgement. QuickBooks' response body to such a write was never received, so a request retrieved with `client.Requests.RetrieveAsync()` that shows `succeeded`, `applied` and `recovered: true` keeps `result` null: retrieve the object by this id. It is null for every other request. A typed batch recovered that way still carries each create member's own `recoveredObjectId` in `result`; the request-level field holds the first write member's.
- A list you keep reading keeps its QuickBooks session open for up to 10 minutes. The 2-minute session cap ended longer list reads with `410 CURSOR_EXPIRED` (`session_ended`), with no way to resume. The 10-second idle window between pages is unchanged. See the Pagination guide.

## 0.9.1 (2026-10-21)

- New error `QBD_MERGE_NOT_ALLOWED` (422, not retryable, outcome `not_applied`) on merges (`qbd.<list>.merge` and merges sent through passthrough or a batch) when QuickBooks Desktop refuses the merge with status 3500 outside the multi-user case. It used to surface as `QBD_REQUEST_ERROR` with QuickBooks' "Unknown Error". `details` carries `qbxmlStatusCode`, `qbxmlStatusMessage`, `requestElement`, `listMergeType`, `sourceId`, `targetId`, `fileMode`, `fileModeObservedAt` and `requestId`; nothing was changed. Do not retry automatically. Customer merges add the diagnosis cause `customer_merge_native_refusal`, which confirms the refusal without claiming a cause; QuickBooks does not report one.
- The passthrough endpoint documents `QBD_MERGE_NOT_ALLOWED` and `QBD_REQUIRES_SINGLE_USER_MODE` for raw `ListMergeRq` requests.

## 0.9.0 (2026-10-19)

- A `Retry-After` longer than about 24.8 days throws the API error without retrying, on every target framework. Past the runtime's `Task.Delay` limit it threw `ArgumentOutOfRangeException`.

## 0.8.0 (2026-10-13)

- A read that was sent, interrupted (for example when QuickBooks closed unexpectedly, HRESULT 0x80040402) and queued for its automatic retry now ends with `QBD_READ_INTERRUPTED` (502, `details.reason`, `details.retry`, `details.firstSentAt`) when the retry is not sent in time. It answered `504 REQUEST_TIMEOUT_NOT_SENT` with `sentAt: null`. A request's `sentAt` is no longer reset to null by the retry.
- New diagnosis cause `quickbooks_closed_unexpectedly`: QuickBooks returned an error instead of a result (0x80040402 when it crashed) and the Web Connector, still running with a stuck update lock, has not checked in since. It ranks above `web_connector_closed`. `diagnosis.connector.lastSeenAt` now counts the calls of a session that ended, not only the last check-in.
- **Breaking:** `qbd.unitOfMeasureSets.delete` is removed. QuickBooks answered status 1000 and Intuit documents that a unit of measure set cannot be deleted; `DELETE /v1/quickbooks-desktop/unit-of-measure-sets/{id}` now answers `422 QBD_OPERATION_UNSUPPORTED` with alternatives (make the set inactive in QuickBooks Desktop) and sends nothing.
- **Breaking:** `qbd.fixedAssetItems.create` requires `assetAccountId`. QuickBooks rejects a fixed asset item without an asset account (status 3180), although the qbXML schema marks it optional.
- Creating or updating a public custom field definition (`ownerId` `"0"`) accepts only `customer`, `vendor`, `employee` and `item` in `assignToObjects` and `removeFromObjects`; other values answer `400 INVALID_PARAMETER` before anything is sent. QuickBooks refused them with status 3351.
- A QuickBooks status 3231 for a request that was alone in its message set carries `details.onlyRequestInMessageSet: true` and says no earlier request caused it. Lead requests and class merges have documented incompatibilities (status 3231 and 3500 on QuickBooks Enterprise 24).
- **Breaking:** a list-object delete (`qbd.<list>.delete`, QuickBooks `ListDel`) no longer always answers `deleted: true`. QuickBooks Desktop can accept the delete and keep the object, inactive and readable by its ID (Enterprise 24 did this in every test). The API reads the object back in the same request: `deleted` is true only when QuickBooks no longer returns it; otherwise `deleted` is false, `deactivated` is true when it is now inactive, and `isActive` holds its state. The result types gain `deactivated` and `isActive`.
- `QBD_REQUEST_ERROR` on a read (for example a payroll report QuickBooks refused with status 3262) has the end-user text "QuickBooks Desktop could not provide this information." It said "did not accept this change". `errors.json` documents `readUserFacingMessage`.
- **Breaking:** custom field definition update and delete take the definition name as the path parameter `definitionName` (it was `name`).
- **Breaking:** one fallback type per union. An item or entity of a kind this SDK does not model, whether QuickBooks returned a kind the API does not model (`objectType` `qbd_unrecognized_item`) or the API added a kind after this SDK version, is an `UnrecognizedItem` / `UnrecognizedEntity` with the shared fields plus `qbxmlElement` and `fields`; its `objectType` is a plain string. `UnknownItem` and `UnknownEntity` are gone.
- **Breaking:** identical enums share one type, used on requests and responses alike, for example `AssignToObject` (also `CustomFieldDefinition.assignToObjects`), `LeadStatus`, `ToDoType`, `ToDoPriority`, `ClearedStatus`, `BillingStatus`, `CustomFieldOperation`, `TransactionKind` and `Outcome`. The per-operation names (`LeadCreateInputStatus`, `CustomFieldDefinitionCreateInputAssignToObject`, `RequestListParamsStatu`, ...) are gone.
- **Breaking:** type renames: `LeadContactsCreateInput` / `LeadContactsUpdateInput` / `LeadContacts` are `LeadContactCreateInput` / `LeadContactUpdateInput` / `LeadContact`; `DeletedCustomFieldDefinition` is `CustomFieldDefinitionDeleted`; the result of `transactions.updateClearedStatus` is `TransactionClearedStatus`, whose `clearedStatus` is a `ClearedStatus`.
- **Breaking:** to-do list parameters lose the name filters (a to-do has no name), and `payrollWageItems.list` no longer takes `cursor` (the list is never paginated; any cursor was refused).
- `IntegrationConnection` (an end user's `integrationConnections`) carries `endUserId`, `disabled` and `setupCompletedAt`, like `EndUserConnection`, which has every `IntegrationConnection` field plus `installs` and `companyFileMismatches`.
- The `createdAt` and `updatedAt` of every `*Voided` result are date-times.
- `CursorExpired`'s `reason` is a typed set (`idle_timeout`, `session_ended`, `quickbooks_restarted`, `evicted`, or a value added later). The cursor-expired error stays a subclass of the invalid-request error, because the API classifies `CURSOR_EXPIRED` as `INVALID_REQUEST_ERROR`; catch it first when you handle the two differently.
- **Breaking:** open enums are `readonly struct` types with a static property per known value (`LeadStatus.Hot`), `Value`, `IsKnown` and an implicit conversion from `string`; they replace the `string` properties and constant classes on responses and the open-enum strings on requests. Closed request enums stay C# `enum`s. `CustomFieldDefinition.AssignToObjects` is `IReadOnlyList<AssignToObject>`; `TransactionClearedStatus.ClearedStatus` replaces `ClearedStatus.ClearedStatusValue`.
- **Breaking:** deletes and merges take the confirmation in the constructor: `new CustomerDeleteParams(Confirm.Yes)`, `new ListMergeInput(Confirm.Yes) { ... }`. The `Confirm` property is read-only, so a forgotten confirmation no longer compiles.
- `CustomFieldValueInput` and `TransactionCustomFieldValueInput` implement `ICustomFieldValueInput`; `ListMergeInput` and `CustomerMergeInput` implement `IListMergeInput`.
- **Breaking:** `CursorExpiredException.Reason` is a `CursorExpiredReason?` and `ApiException.Outcome` an `Outcome?`.
- **Breaking:** a list-object delete's `deleted` and `deactivated` can be null: QuickBooks accepted the delete but reading the record back failed. The request then succeeds with `outcome` applied and a new `QBD_DELETE_NOT_VERIFIED` warning; do not send the delete again. A failed write the API verified as applied keeps `outcome` applied and is not retryable.
- List-object delete results gain `retainedBecause`: `multi_user_mode` when QuickBooks kept the record because the company file was open in multi-user mode (it deletes in single-user mode).
- New error code `QBD_REQUIRES_SINGLE_USER_MODE` (`409`, not retryable, outcome `not_applied`): merges and custom field definition deletes are refused before sending while the company file is open in multi-user mode, and custom field values QuickBooks refuses there (status 3180 or 3120) map to it. `integrationConnections[].companyFile.fileMode` (`single_user` / `multi_user`) shows the mode of the last session.
- A lead request QuickBooks does not process (status 3231, even a plain lead list) answers `422 QBD_OPERATION_UNSUPPORTED` with alternatives instead of `QBD_REQUEST_ERROR`.
- `qbd.vehicleMileage.delete` reads the trip first: an unknown ID answers `404 QBD_OBJECT_NOT_FOUND`; an existing trip answers `422 QBD_OPERATION_UNSUPPORTED` (QuickBooks refuses the delete with status 3160 even on a fresh company file) without sending the delete.
- The `quickbooks_closed_unexpectedly` diagnosis needs QuickBooks' "Unexpected error" (HRESULT 0x80040402) in a session the Web Connector never closed, and silence since its last contact; its steps first have the end user check that QuickBooks closed and no other application is updating.
- Batches (`qbd.batch`) follow the same rules: a list-delete member reads the record back (`deleted`, `deactivated`, `retainedBecause`, and a `QBD_DELETE_NOT_VERIFIED` member warning when the read-back failed), a batch holding a merge or custom field definition delete is refused with `409 QBD_REQUIRES_SINGLE_USER_MODE` in multi-user mode (`details.index` names the member), a lead member QuickBooks does not process is `QBD_OPERATION_UNSUPPORTED`, a vehicle mileage delete member is refused with `422 QBD_OPERATION_UNSUPPORTED`, and batch delete and merge members require `confirm` like the typed calls.
- **Breaking:** a batch member for custom field definition update or delete takes `pathParams.definitionName` (was `pathParams.name`), as the typed calls do.
- **Breaking:** the batch's `onError` is the shared open enum `BatchOnError` on the request and the result (was `BatchInputOnError` on `BatchInput`); a batch member's `outcome` is `Outcome`, like the error's.
- A custom field definition delete reads the owner's definitions back in the same request: `CustomFieldDefinitionDeleted` gains `deleted` (true only when the definition is gone, false when QuickBooks kept it, null when the read-back failed with a `QBD_DELETE_NOT_VERIFIED` warning) and `retainedBecause` (`multi_user_mode` or `unknown`), on the typed call and as a batch member.
- `QBD_REQUIRES_SINGLE_USER_MODE` now needs QuickBooks' own evidence: a custom field value refused with another 3180/3120 message keeps its code (for example not found, or `QBD_TRANSIENT_ERROR` for a record modified by another user); a generic data-extension refusal in multi-user mode keeps its code with `details.possibleCause: multi_user_mode`.
- A batch member QuickBooks refused is `not_applied` in its result and its error, whatever other members did; a lead member under `continueOnError` after another member failed is `QBD_OPERATION_UNSUPPORTED`, not `not_processed`; the vehicle mileage refusal carries `details.index`.
- New error code `QBD_REAUTHORIZATION_REQUIRED` (`ErrorCodes.QbdReauthorizationRequired`): `503`, not retryable. QuickBooks answered the Web Connector with 0x80040435 and asks its Admin to reauthorize the application in Edit > Preferences > Integrated Applications; nothing was sent. It answered `QBD_CONNECTION_ERROR`. New diagnosis cause `quickbooks_reauthorization_required`.
- A company file QuickBooks cannot reach at its stored location (0x80040408 for a path on a drive letter other than C:, usually a disconnected mapped network drive, or for the same path twice in a row) answers `QBD_COMPANY_FILE_NOT_FOUND` with `details.reason` `path_unreachable`, `details.pathKind` and `details.refusals`, and the new diagnosis cause `company_file_not_found` ranks first. It answered `QBD_WRONG_COMPANY_FILE_OPEN` ("a different company file is open").
- A QuickBooks status 3170 whose message says the record is in use, locked or being edited answers `409 QBD_OBJECT_IN_USE` with the `record_in_use` diagnosis (not retryable for a deletion). It answered `422 QBD_REQUEST_ERROR`. QuickBooks does not lock every open record, so the documentation no longer promises that an open window blocks a change.
- A payment item or job type name that is already in use answers `409 QBD_DUPLICATE_NAME` with `param` `name` (QuickBooks status 3180). It answered `422 QBD_REQUEST_ERROR`.
- `qbd.customFieldDefinitions.list` without filters returns the public definitions (`ownerId` `"0"`); it returned none. `ownerIds` together with `assignToObjects` lists the definitions of those owners assigned to those record types, private ones included; the combination was refused.
- Vehicle mileage `createdAt` and `updatedAt` are date-times: midnight UTC when QuickBooks reports only a date. They were plain dates, which the Java SDK could not parse.
- A single request ends its Web Connector session as soon as QuickBooks answers it, so QuickBooks no longer counts the application as using the company file for 2 seconds afterwards; only a request sent within 30 seconds of another keeps the session open for the next one.

## 0.7.0 (2026-10-12)

- New `client.Qbd.BatchAsync()`: up to 25 typed QuickBooks Desktop operations in one Web Connector round trip. Each member is the member class of its operation (`new BatchCustomerCreateInput { Body = ... }`, which sets `OperationId` itself) and each result is an instance of its operation's result class (`BatchCustomerCreateResult`, whose `Data` is a `Customer`), or `UnknownBatchResult` for an operation added later; pattern-match on the class. One idempotency key covers the batch; a lost response throws `OutcomeUnknownException` with `Details["members"]` and is never retried.
- A batch whose response was lost and whose create members the API later found in QuickBooks by their `ExternalId` returns each such member with `Data` null and the record's QuickBooks ID in `RecoveredObjectId` (on every batch result: `string?`), on `client.Requests.RetrieveAsync()` and on an idempotent replay.
- New error code `QBD_REQUEST_NOT_PROCESSED` (`ErrorCodes.QbdRequestNotProcessed`): `409`, not retryable. QuickBooks skipped a batch member because an earlier member failed under `stopOnError` (status 3231).
- **Breaking (types only):** the credit card request info of receive payments is the class `QbdRequest`. It was deserialized as the request resource class `Request` by mistake, so its properties read as null.
- Change feed subscriptions: `client.ChangeFeedSubscriptions.CreateAsync()`, `ListAsync()`, `RetrieveAsync()`, `UpdateAsync()` and `DeleteAsync()` (`/v1/change-feed-subscriptions`). A subscription polls every connected end user of the project for changed and deleted records of the listed resources and sends `data.changed` webhooks with their IDs. New webhook event type `WebhookEventTypes.DataChanged` (`data.changed`). New error code `CHANGE_FEED_SUBSCRIPTION_LIMIT_REACHED` (`422`, not retryable).

## 0.6.0 (2026-10-12)

- **Breaking:** the list parameters type of `qbd.classes.list` is renamed from `ClasseListParams` to `ClassListParams` (the generator dropped only the final "s" of "classes"). Rename the type in your code; nothing else changes. No other type name was affected.
- `client.WebhookEndpoints.RotateSecretAsync()` works: the API now honors the Idempotency-Key the client always sends (a retry returns the same new secret without rotating twice) and answers an unknown endpoint ID with `404 RESOURCE_MISSING`. It answered `400 INVALID_PARAMETER`. Clarification: for seven days, an identical rotation retry with the original key returns the secret only if still current. After expiry the key can rotate it again.
- New error code `QBD_SALES_TAX_THROUGH_DATE_TOO_EARLY` (`ErrorCodes.QbdSalesTaxThroughDateTooEarly`): `422`, not retryable. QuickBooks refused a sales tax payment check and asked for a later sales tax 'through' date (status 3140); nothing changed. If the end user records the sales tax in QuickBooks instead, read and link that check rather than creating another. It answered `QBD_REFERENCE_NOT_FOUND` on `vendorId`.
- A sales representative initial that is already in use answers `409 QBD_DUPLICATE_NAME` with `param` `initial` (QuickBooks status 3180). It answered `422 QBD_REQUEST_ERROR`.
- `QBD_OBJECT_IN_USE` is `retryable` only when the record is open or locked in QuickBooks. A deletion or void refused because other records still use the object is `retryable: false`, so the client no longer treats it as worth repeating.
- Status 3390 (too many open QuickBooks list iterators) is `QBD_TRANSIENT_ERROR` with `details.reason` `max_iterators`. The API now stops the QuickBooks iterator of a cursor you stop reading (after about 10 seconds idle, or when a fourth cursor list starts for the same end user), so breaking out of a list loop early no longer uses up QuickBooks' iterator limit.
- Report validation: `missing_checks` requires `accountIds` or `accountFullNames`, the job detail reports require `entityIds` or `entityFullNames`, and `physical_inventory_worksheet` rejects `reportDateMacro`, each with `400 INVALID_PARAMETER` naming the parameter. Unit of measure set create rejects `isActive: false`, which QuickBooks ignores.
- New error code `QBD_TRANSIENT_ERROR` (`ErrorCodes.QbdTransientError`): `503`, retryable, outcome `not_applied`. QuickBooks was briefly busy (status 3390, or 3180 when a list was modified by another user) and changed nothing. The client retries it automatically with the same idempotency key, which now runs the write again instead of replaying the error. These answered `QBD_REQUEST_ERROR` (`422`, not retryable).

### Operations added in this release

Listed after the release (2026-10-12): the entry above named the fixes but not the operations 0.6.0 added. 155 new operations, by operation ID (method names follow each SDK's conventions):

- `qbd.accounts`: `delete`, `merge`, `setCustomField`
- `qbd.billCheckPayments`: `setCustomField`
- `qbd.billCreditCardPayments`: `setCustomField`
- `qbd.billingRates`: `create`, `delete`, `list`, `retrieve`
- `qbd.bills`: `setCustomField`
- `qbd.buildAssemblies`: `setCustomField`
- `qbd.checks`: `setCustomField`
- `qbd.classes`: `delete`, `merge`
- `qbd.creditCardCharges`: `setCustomField`
- `qbd.creditCardCredits`: `setCustomField`
- `qbd.creditCardRefunds`: `setCustomField`
- `qbd.creditMemos`: `setCustomField`
- `qbd.currencies`: `delete`
- `qbd.customFieldDefinitions`: `create`, `delete`, `list`, `update`
- `qbd.customerMessages`: `create`, `delete`, `list`, `retrieve`
- `qbd.customerTypes`: `delete`
- `qbd.customers`: `delete`, `merge`, `setCustomField`
- `qbd.dateDrivenTerms`: `delete`
- `qbd.deposits`: `setCustomField`
- `qbd.discountItems`: `delete`, `merge`, `setCustomField`
- `qbd.employees`: `delete`, `setCustomField`
- `qbd.entities`: `list`, `retrieve`
- `qbd.estimates`: `setCustomField`
- `qbd.fixedAssetItems`: `create`, `delete`, `list`, `retrieve`, `setCustomField`, `update`
- `qbd.inventoryAdjustments`: `setCustomField`
- `qbd.inventoryAssemblyItems`: `canBuild`, `delete`, `setCustomField`
- `qbd.inventoryItems`: `delete`, `merge`, `setCustomField`
- `qbd.inventorySites`: `delete`
- `qbd.inventoryTransfers`: `create`, `delete`, `list`, `retrieve`, `update`
- `qbd.invoices`: `setCustomField`
- `qbd.itemGroups`: `delete`, `merge`, `setCustomField`
- `qbd.itemReceipts`: `setCustomField`
- `qbd.items`: `list`, `retrieve`
- `qbd.jobTypes`: `create`, `delete`, `list`, `retrieve`
- `qbd.journalEntries`: `setCustomField`
- `qbd.leads`: `create`, `list`, `retrieve`, `update`
- `qbd.nonInventoryItems`: `delete`, `merge`, `setCustomField`
- `qbd.otherChargeItems`: `delete`, `merge`, `setCustomField`
- `qbd.otherNames`: `delete`, `setCustomField`
- `qbd.paymentItems`: `create`, `delete`, `list`, `merge`, `retrieve`, `setCustomField`, `update`
- `qbd.paymentMethods`: `delete`
- `qbd.payrollNonWageItems`: `delete`, `list`, `retrieve`
- `qbd.payrollWageItems`: `delete`, `update`
- `qbd.priceLevels`: `delete`
- `qbd.purchaseOrders`: `setCustomField`
- `qbd.receivePayments`: `setCustomField`
- `qbd.salesOrders`: `setCustomField`
- `qbd.salesReceipts`: `setCustomField`
- `qbd.salesRepresentatives`: `delete`
- `qbd.salesTaxCodes`: `delete`
- `qbd.salesTaxGroupItems`: `delete`, `merge`, `setCustomField`
- `qbd.salesTaxItems`: `delete`, `merge`, `setCustomField`
- `qbd.salesTaxPaymentChecks`: `setCustomField`
- `qbd.serviceItems`: `delete`, `merge`, `setCustomField`
- `qbd.shippingMethods`: `delete`
- `qbd.standardTerms`: `delete`
- `qbd.statementCharges`: `create`, `delete`, `list`, `retrieve`, `setCustomField`, `update`, `void`
- `qbd.subtotalItems`: `delete`, `merge`, `setCustomField`
- `qbd.toDos`: `create`, `delete`, `list`, `retrieve`, `update`
- `qbd.transactions`: `updateClearedStatus`
- `qbd.unitOfMeasureSets`: `delete`
- `qbd.vehicleMileage`: `create`, `delete`, `list`, `retrieve`
- `qbd.vehicles`: `create`, `delete`, `list`, `retrieve`, `update`
- `qbd.vendorCredits`: `setCustomField`
- `qbd.vendorTypes`: `create`, `delete`, `list`, `retrieve`
- `qbd.vendors`: `delete`, `merge`, `setCustomField`
- `qbd.workersCompCodes`: `create`, `delete`, `list`, `retrieve`, `update`

## 0.5.4 (2026-10-09)

- New error code `ROUTE_NOT_FOUND` (`ErrorCodes.RouteNotFound`): a `404` for a method and path the API has no endpoint for, such as the API root. These answered `RESOURCE_MISSING`, whose cause describes a missing ID.
- The NuGet package carries the Desktop Accounting API icon, which nuget.org shows next to the package.

## 0.5.3 (2026-10-09)

- Released in lockstep with the other Desktop Accounting API packages; no entries for this package.

## 0.5.2 (2026-10-09)

- Released in lockstep with the other Desktop Accounting API packages; no entries for this package.

## 0.5.1 (2026-10-09)

- `ApiResponse<T>.RequestId` and `Page<T>.RequestId` after a long-polled call are the ID of the request that produced the result (the 504's `details.requestId`), which `client.Requests.RetrieveAsync()` finds. They were the last poll's ID, which answers `404`. The poll's own ID stays in `Headers["Daapi-Request-Id"]`.
- The README says that required input properties are checked before the request is sent, not by the compiler: a missing one, such as `FiscalYear` on `ReportBudgetSummaryParams`, throws `DaapiException` and nothing is sent.
- `QBD_OBJECT_IN_USE` errors (QuickBooks status 3175 or 3176, a record open for editing or locked by another user) carry `details.diagnosis` with the new diagnosis cause `record_in_use`: close the edit window in QuickBooks, then retry. The cause's `details.lockedBy` names the user when QuickBooks does. The request's `diagnosis` has the same cause.

## 0.5.0 (2026-10-09)

- A read that hits the server timeout (`504 QBD_REQUEST_TIMEOUT` with outcome `not_applicable`) is long-polled like a write: the SDK waits on `GET /v1/requests/{id}` until the call's deadline and returns the result or throws `RequestPendingException`, instead of throwing the 504 at once. The rule is the same in every SDK: HTTP 504, code `QBD_REQUEST_TIMEOUT` and a `details.requestId`, whatever the outcome. Such a 504 is never retried.
- **Breaking:** `ApiResponse<T>.Warnings` is the number of QuickBooks warnings (`int`, 0 when the `Daapi-Warnings` header is absent), not the header text. Read `Headers["Daapi-Warnings"]` for the raw value.
- **Breaking (types):** Response prices, rates and percentages (for example `QbdInvoiceLine.rate`, `QbdSalesOrPurchaseDetail.price`, `ratePercent`) carry the same decimal pattern as their inputs and as amounts, so they are `decimal` instead of `string`.
- The README documents resuming a list from a stored `NextCursor` (`new InvoiceListParams {{ Cursor = savedCursor }}`), now covered by the cross-language conformance suite.

## 0.4.0 (2026-10-08)

- Warning code `QBD_PERSONAL_DATA_WITHHELD`: employee responses carry one warning per `Ssn` that QuickBooks withheld because the integration may not read personal data (`Ssn` stays `null`; `Daapi-Warnings` counts the warnings).
- `PersonalDataAccess` on an end user's integration connections: `allowed`, `denied` or `unknown`.
- A failed passthrough's error `Details["requests"]` lists the status code, severity and message of every qbXML message, so a message skipped by `stopOnError` is visible.

## 0.3.0 (2026-10-08)

- **Breaking:** `Qbd.Reports.BudgetSummaryAsync` now takes `ReportBudgetSummaryParams` as a required argument, and `FiscalYear` is required in it. The API always rejected a budget report without it (`400 INVALID_PARAMETER`, `param: "fiscalYear"`), so no working call changes behavior; a call without the params no longer compiles. A params object without `FiscalYear` still compiles and throws `DaapiException` before sending, instead of the API error. Set `FiscalYear`, for example `new ReportBudgetSummaryParams { ReportType = ..., FiscalYear = 2026 }`.
- `WebhookEventTypes.ConnectionCompanyFileRemarked` (`connection.company_file_remarked`): the marker that identifies a connection's company file was created, written back after the file lost it (for example a restored backup) or adopted from the file; `data.reason` is `marker_created`, `marker_restored` or `marker_adopted`.
- After `504 QBD_REQUEST_TIMEOUT`, any failure while waiting for the request (a poll answered `429`, `5xx` or `404`, a network error or a timeout) throws `RequestPendingException` with `RequestId`, `TimeoutError` (the 504, also the inner exception), `PollError` and `IdempotencyKey`. It never surfaces the poll's own retryable exception, which read as "safe to resend" and could duplicate a write. `RequestHandle.WaitAsync` follows the same rule.
- Waiting for a pending request stays inside the call's deadline (`TotalTimeout`, else `Timeout`): each poll, retry and backoff is cut off at the deadline.
- `IdempotencyKey` on every exception thrown for a write (generated or yours), on `ApiResponse<T>` and on `RequestHandle<T>`.
- A request that succeeded in QuickBooks but whose answer the API could not map (`request.error`, for example `QBD_RESPONSE_UNREADABLE` with outcome `applied`) throws that typed exception instead of a generic `DaapiException`.
- Exceptions thrown by `RequestHandle<T>.WaitAsync` and `ResultAsync` carry the handle's `IdempotencyKey`.
- A poll answer that arrives after the budget is not returned, even a settled one; the call throws `RequestPendingException` with that snapshot.

## 0.2.1 (2026-10-07)

Generated from API contract sha256 `b5774d24bc81`. Documentation only; no API surface change.

- `updatedAt` and `revisionNumber` descriptions say that QuickBooks changes them at most once per second: an incremental sync should overlap `updatedAfter` and deduplicate by `id` and `revisionNumber`.
- The fixes for status 3261 (`QBD_INSUFFICIENT_PERMISSION`) name the personal-data checkbox in QuickBooks and what to do when it is gray: send the end user a new setup link and choose "Enable payroll access".
- Item sites document what QuickBooks returns without Advanced Inventory: an empty list, and `404 QBD_OBJECT_NOT_FOUND` from retrieve, rather than an error.

## 0.2.0 (2026-10-07)

- `ClientOptions.DefaultHeaders`, and `TotalTimeout` on `ClientOptions` and `RequestOptions`: a time budget for a whole call, including retries and the wait for a pending request.
- A base URL ending in `/v1` (Conductor's form) no longer produces `/v1/v1/...`.
- `Pager<T>` requests the next page only when the iteration needs it, so a loop that stops early sends no extra QuickBooks query. While iterating items, a page held for more than 2 seconds makes the SDK request the next page in the background; `ListAllAsync()` always reads ahead.
- README: "Porting from Conductor".

## 0.1.1 (2026-10-06)

Generated from API contract sha256 `1cc3058cecb5`, the same contract as 0.1.0. No API surface change.

- The README is rewritten: install with exact package coordinates, authentication, a quickstart, common workflows, errors, async requests and webhooks, versioning and support. Every code sample in it is compiled against the package before release, and the quickstart runs against a mock server.

## 0.1.0 (2026-10-06)

First release, generated from API contract 1.0.0 (sha256 `1cc3058cecb5`).

- `DesktopAccountingApiClient` with typed async methods for all 275 operations, `ForEndUser`, per-call `RequestOptions` and `...WithResponseAsync` raw-response variants.
- Typed models and inputs: `decimal` money with preserved scale, `DateOnly` dates, `DateTimeOffset` timestamps, open enums as strings with constants, inputs that send only what you set (explicit `null` clears).
- `Pager<T>` (`IAsyncEnumerable<T>`) with one page of read-ahead and `CursorExpiredException` progress fields.
- Retries for network errors, `429` and retryable `5xx` with exponential backoff and `Retry-After`; an idempotency key per write, reused across retries; long polling after `504 QBD_REQUEST_TIMEOUT`.
- Async mode through `Enqueue` accessors returning `RequestHandle<T>`.
- Typed exceptions per error type with every error field, and `ErrorCodes` / `ErrorTypes` constants.
- Standard Webhooks verification (`WebhookVerifier`, `client.Webhooks`).
- Targets `netstandard2.0` and `net8.0`.
