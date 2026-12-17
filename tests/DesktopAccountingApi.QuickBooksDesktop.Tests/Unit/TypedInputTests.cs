using System.Linq;
using System.Text.Json;
using DesktopAccountingApi.QuickBooksDesktop.Models;
using Xunit;

namespace DesktopAccountingApi.QuickBooksDesktop.Tests.Unit;

// Gap G4: confirm required at compile time, open enums as typed values, shared input interfaces.
public class TypedInputTests
{
    [Fact]
    public void Delete_parameters_take_Confirm_Yes_and_send_confirm_true()
    {
        var p = new CustomerDeleteParams(Confirm.Yes);
        Assert.True(p.Confirm);
        Assert.Equal(new[] { "confirm=true" }, p.ToQuery().Select(kv => kv.Key + "=" + kv.Value));
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new CustomerDeleteParams((Confirm)7));
    }

    [Fact]
    public void Merge_input_takes_Confirm_Yes_and_writes_it_in_the_body()
    {
        var input = new ListMergeInput(Confirm.Yes) { RevisionNumber = "1", MergeIntoId = "80000002-1", MergeIntoRevisionNumber = "2" };
        var json = JsonSerializer.Serialize(input, DesktopAccountingApiJson.Options);
        Assert.Equal("{\"revisionNumber\":\"1\",\"mergeIntoId\":\"80000002-1\",\"mergeIntoRevisionNumber\":\"2\",\"confirm\":true}", json);
        IListMergeInput shared = new CustomerMergeInput(Confirm.Yes) { RevisionNumber = "1", MergeIntoId = "80000002-1", MergeIntoRevisionNumber = "2" };
        Assert.True(shared.Confirm);
        Assert.Equal("80000002-1", shared.MergeIntoId);
    }

    [Fact]
    public void Open_enums_are_typed_and_keep_unknown_values()
    {
        var input = new LeadUpdateInput { RevisionNumber = "1", FullName = "Lead", Status = LeadStatus.Warm };
        Assert.Contains("\"status\":\"warm\"", JsonSerializer.Serialize(input, DesktopAccountingApiJson.Options));
        var lead = JsonSerializer.Deserialize<Lead>("{\"id\":\"1\",\"objectType\":\"qbd_lead\",\"status\":\"lukewarm\"}", DesktopAccountingApiJson.Options)!;
        Assert.Equal("lukewarm", lead.Status!.Value.Value);
        Assert.False(lead.Status.Value.IsKnown);
        Assert.True(LeadStatus.Hot.IsKnown);
        Assert.True(lead.Status == "lukewarm");
        var definition = JsonSerializer.Deserialize<CustomFieldDefinition>("{\"assignToObjects\":[\"customer\",\"invoice\"]}", DesktopAccountingApiJson.Options)!;
        Assert.Equal(new[] { AssignToObject.Customer, AssignToObject.Invoice }, definition.AssignToObjects);
        var cleared = JsonSerializer.Deserialize<TransactionClearedStatus>("{\"clearedStatus\":\"cleared\"}", DesktopAccountingApiJson.Options)!;
        Assert.Equal(ClearedStatus.Cleared, cleared.ClearedStatus);
    }

    [Fact]
    public void Custom_field_value_inputs_share_an_interface()
    {
        ICustomFieldValueInput list = new CustomFieldValueInput { Operation = CustomFieldOperation.Update, Name = "Region", Value = "West" };
        ICustomFieldValueInput transaction = new TransactionCustomFieldValueInput { Operation = CustomFieldOperation.Update, Name = "Region", Value = "West", TransactionLineId = "1-1" };
        Assert.Equal(list.Name, transaction.Name);
        Assert.Equal(list.Operation, transaction.Operation);
    }

    private static PurchaseItemLineCreateInput LinkedLine() => new() { Quantity = 2, LinkToTransactionLine = new LinkToTransactionLineCreateInput { TransactionId = "PO-1", TransactionLineId = "PO-1-L2" } };

    private static ItemLineCreateInput PlainLine() => new() { ItemId = "80000001-1", Quantity = 1 };

    private const string MixedJson = "{\"vendorId\":\"V-1\",\"itemLines\":[{\"itemId\":\"80000001-1\",\"quantity\":1},{\"quantity\":2,\"linkToTransactionLine\":{\"transactionId\":\"PO-1\",\"transactionLineId\":\"PO-1-L2\"}}]}";

    // ItemLines and PurchaseItemLines are two properties over one itemLines field: IsSet and Unset
    // take either C# name or the wire name, and unsetting through one clears the other.
    [Fact]
    public void Bill_and_item_receipt_item_lines_answer_to_both_property_names()
    {
        foreach (var make in new System.Func<InputObject>[] { () => new BillCreateInput { VendorId = "V-1" }, () => new ItemReceiptCreateInput { VendorId = "V-1" } })
        {
            var names = new[] { "ItemLines", "PurchaseItemLines", "itemLines" };
            foreach (var setThrough in new[] { "ItemLines", "PurchaseItemLines" })
            {
                foreach (var unsetThrough in names)
                {
                    var input = make();
                    switch (input)
                    {
                        case BillCreateInput b when setThrough == "ItemLines": b.ItemLines = new[] { PlainLine() }; break;
                        case BillCreateInput b: b.PurchaseItemLines = new IItemLineCreateInput[] { LinkedLine() }; break;
                        case ItemReceiptCreateInput r when setThrough == "ItemLines": r.ItemLines = new[] { PlainLine() }; break;
                        case ItemReceiptCreateInput r: r.PurchaseItemLines = new IItemLineCreateInput[] { LinkedLine() }; break;
                    }
                    foreach (var name in names) Assert.True(input.IsSet(name), $"{input.GetType().Name}: set through {setThrough}, IsSet({name})");
                    input.Unset(unsetThrough);
                    foreach (var name in names) Assert.False(input.IsSet(name), $"{input.GetType().Name}: unset through {unsetThrough}, IsSet({name})");
                    Assert.Equal("{\"vendorId\":\"V-1\"}", JsonSerializer.Serialize(input, input.GetType(), DesktopAccountingApiJson.Options));
                }
            }
            Assert.Throws<System.ArgumentException>(() => make().IsSet("PurchaseItemLine"));
        }
    }

    [Fact]
    public void A_mixed_item_line_list_round_trips_with_its_link()
    {
        var bill = new BillCreateInput { VendorId = "V-1", PurchaseItemLines = new IItemLineCreateInput[] { PlainLine(), LinkedLine() } };
        var receipt = new ItemReceiptCreateInput { VendorId = "V-1", PurchaseItemLines = new IItemLineCreateInput[] { PlainLine(), LinkedLine() } };
        Assert.Equal(MixedJson, JsonSerializer.Serialize(bill, DesktopAccountingApiJson.Options));
        Assert.Equal(MixedJson, JsonSerializer.Serialize(receipt, DesktopAccountingApiJson.Options));
        var back = JsonSerializer.Deserialize<BillCreateInput>(MixedJson, DesktopAccountingApiJson.Options)!;
        var lines = back.PurchaseItemLines!;
        Assert.IsType<ItemLineCreateInput>(lines[0]);
        var linked = Assert.IsType<PurchaseItemLineCreateInput>(lines[1]);
        Assert.Equal("PO-1", linked.LinkToTransactionLine!.TransactionId);
        Assert.Equal("PO-1-L2", linked.LinkToTransactionLine.TransactionLineId);
        Assert.Null(linked.ItemId);
        Assert.Throws<System.InvalidOperationException>(() => back.ItemLines);
        Assert.Equal(MixedJson, JsonSerializer.Serialize(back, DesktopAccountingApiJson.Options));
        var backReceipt = JsonSerializer.Deserialize<ItemReceiptCreateInput>(MixedJson, DesktopAccountingApiJson.Options)!;
        Assert.Equal(MixedJson, JsonSerializer.Serialize(backReceipt, DesktopAccountingApiJson.Options));
        // Batch members carry the same body.
        Assert.Equal("{\"operationId\":\"qbd.bills.create\",\"body\":" + MixedJson + "}", JsonSerializer.Serialize(new BatchBillCreateInput { Body = bill }, DesktopAccountingApiJson.Options));
        Assert.Equal("{\"operationId\":\"qbd.itemReceipts.create\",\"body\":" + MixedJson + "}", JsonSerializer.Serialize(new BatchItemReceiptCreateInput { Body = receipt }, DesktopAccountingApiJson.Options));
        // An old plain list still reads back through ItemLines, and the last assignment replaces the list.
        var oldJson = "{\"vendorId\":\"V-1\",\"itemLines\":[{\"itemId\":\"80000001-1\",\"quantity\":1}]}";
        var old = new BillCreateInput { VendorId = "V-1", ItemLines = new[] { PlainLine() } };
        Assert.Equal("80000001-1", Assert.Single(old.ItemLines!).ItemId);
        Assert.Equal(oldJson, JsonSerializer.Serialize(old, DesktopAccountingApiJson.Options));
        bill.ItemLines = new[] { PlainLine() };
        Assert.Equal("80000001-1", Assert.Single(bill.ItemLines!).ItemId);
        Assert.Equal(oldJson, JsonSerializer.Serialize(bill, DesktopAccountingApiJson.Options));
        Assert.Equal("{\"vendorId\":\"V-1\",\"itemLines\":[{\"itemId\":\"80000001-1\",\"quantity\":1}]}", JsonSerializer.Serialize(JsonSerializer.Deserialize<ItemReceiptCreateInput>(oldJson, DesktopAccountingApiJson.Options)!, DesktopAccountingApiJson.Options));
    }
}
