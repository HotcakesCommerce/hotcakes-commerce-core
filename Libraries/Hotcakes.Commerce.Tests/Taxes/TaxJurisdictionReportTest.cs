#region License

// Distributed under the MIT License
// ============================================================
// Copyright (c) 2019 Hotcakes Commerce, LLC
// Copyright (c) 2020-present Upendo Ventures, LLC
//
// Permission is hereby granted, free of charge, to any person obtaining a copy of this software
// and associated documentation files (the "Software"), to deal in the Software without restriction,
// including without limitation the rights to use, copy, modify, merge, publish, distribute,
// sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all copies or
// substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

#endregion

using System.Collections.Generic;
using System.Linq;
using Hotcakes.Commerce.Orders;
using Hotcakes.Commerce.Taxes;
using Hotcakes.CommerceDTO.v1.Orders;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hotcakes.Commerce.Tests.Taxes
{
    /// <summary>
    ///     Tests the tax-by-jurisdiction-and-schedule report aggregation (issue #608).
    /// </summary>
    [TestClass]
    public class TaxJurisdictionReportTest
    {
        private static readonly Dictionary<long, string> Schedules = new Dictionary<long, string>
        {
            {1, "Default"},
            {2, "Prewritten Software / SaaS"},
            {3, "Digital Products - Excluded"}
        };

        private static LineItem Line(long schedule, string jurisdiction, decimal lineTotal, decimal taxPortion,
            long? taxId = 10)
        {
            var item = new LineItem
            {
                TaxSchedule = schedule,
                LineTotal = lineTotal,
                TaxPortion = taxPortion
            };
            if (taxId.HasValue)
                item.SetAppliedTax(taxId.Value, jurisdiction);
            return item;
        }

        private static List<TaxJurisdictionReportLine> Build(IEnumerable<LineItem> items, bool isVat = false)
        {
            return BuildOrders(new[] {new TaxReportOrder {Items = items.ToList()}}, isVat);
        }

        private static List<TaxJurisdictionReportLine> BuildOrders(IEnumerable<TaxReportOrder> orders,
            bool isVat = false)
        {
            return TaxJurisdictionReport.Build(orders, isVat, id => Schedules.ContainsKey(id) ? Schedules[id] : null);
        }

        /// <summary>
        ///     Taxable sales are net of order-level discounts, spread per unit like the tax calculation:
        ///     a $100 item with a $20 order coupon and $8 tax reports $80 of taxable sales.
        /// </summary>
        [TestMethod]
        public void Build_SubtractsOrderDiscountsLikeTheTaxCalculation()
        {
            var order = new TaxReportOrder
            {
                TotalOrderDiscounts = -20m,
                Items = new List<LineItem> {Line(1, "BELL", 100m, 8m)}
            };

            var report = BuildOrders(new[] {order});

            Assert.AreEqual(80m, report[0].TaxableSales);
            Assert.AreEqual(8m, report[0].TaxCollected);
        }

        /// <summary>
        ///     The discount is spread by quantity over lines that share it; exempt lines and lines without a store
        ///     schedule keep their full total.
        /// </summary>
        [TestMethod]
        public void Build_SpreadsOrderDiscountOnlyOverSharingLines()
        {
            var twoUnits = Line(1, "BELL", 60m, 4.5m);
            twoUnits.Quantity = 2;
            var exempt = Line(3, "", 50m, 0m, null);
            exempt.IsTaxExempt = true;
            var noSchedule = Line(99, "", 40m, 0m, null);
            var order = new TaxReportOrder
            {
                TotalOrderDiscounts = -30m,
                Items = new List<LineItem> {twoUnits, Line(2, "BELL", 30m, 2m), exempt, noSchedule}
            };

            var report = BuildOrders(new[] {order});

            Assert.AreEqual(40m, report.Single(r => r.TaxScheduleId == 1).TaxableSales);
            Assert.AreEqual(20m, report.Single(r => r.TaxScheduleId == 2).TaxableSales);
            Assert.AreEqual(50m, report.Single(r => r.TaxScheduleId == 3).NontaxableSales);
            Assert.AreEqual(40m, report.Single(r => r.TaxScheduleId == 99).NontaxableSales);
        }

        /// <summary>Recurring orders already have order discounts in their line totals, so none is subtracted.</summary>
        [TestMethod]
        public void Build_DoesNotSubtractDiscountTwiceForRecurringOrders()
        {
            var order = new TaxReportOrder
            {
                TotalOrderDiscounts = -20m,
                IsRecurring = true,
                Items = new List<LineItem> {Line(1, "BELL", 80m, 8m)}
            };

            Assert.AreEqual(80m, BuildOrders(new[] {order})[0].TaxableSales);
        }

        /// <summary>The shared per-unit discount matches the tax calculation's rule.</summary>
        [TestMethod]
        public void PerUnitOrderDiscount_CountsOnlySharingQuantity()
        {
            var a = Line(1, "", 10m, 0m, null);
            a.Quantity = 3;
            var exempt = Line(1, "", 10m, 0m, null);
            exempt.IsTaxExempt = true;
            var none = Line(-1, "", 10m, 0m, null);

            var perUnit = TaxDiscountAllocation.PerUnitOrderDiscount(new ITaxable[] {a, exempt, none}, -6m,
                id => id == 1);

            Assert.AreEqual(-2m, perUnit);
            Assert.AreEqual(0m, TaxDiscountAllocation.PerUnitOrderDiscount(new ITaxable[] {a}, 0m, id => true));
            Assert.AreEqual(0m, TaxDiscountAllocation.PerUnitOrderDiscount(new ITaxable[] {exempt}, -6m, id => true));
        }

        /// <summary>
        ///     Rebuilding an order's lines from a DTO that omits the applied tax (an older API client) keeps the
        ///     values recorded on the existing lines with the same id.
        /// </summary>
        [TestMethod]
        public void Order_FromDtoKeepsAppliedTaxOfExistingLinesWhenOmitted()
        {
            var order = new Order();
            var existing = new LineItem {Id = 7};
            existing.SetAppliedTax(42, "BELL");
            order.Items.Add(existing);

            var dto = new OrderDTO {Items = new List<LineItemDTO> {new LineItemDTO {Id = 7}, new LineItemDTO {Id = 8}}};
            order.FromDTO(dto);

            Assert.AreEqual(42L, order.Items[0].AppliedTaxId);
            Assert.AreEqual("BELL", order.Items[0].TaxJurisdictionCode);
            Assert.IsNull(order.Items[1].AppliedTaxId);
            Assert.AreEqual(string.Empty, order.Items[1].TaxJurisdictionCode);
        }

        /// <summary>Lines are grouped by tax schedule and jurisdiction code.</summary>
        [TestMethod]
        public void Build_GroupsByScheduleAndJurisdiction()
        {
            var report = Build(new[]
            {
                Line(1, "BELL", 100m, 11.25m),
                Line(1, "BELL", 50m, 5.63m),
                Line(1, "LOMITA", 20m, 2.25m),
                Line(2, "BELL", 300m, 33.75m)
            });

            Assert.AreEqual(3, report.Count);
            var bellDefault = report.Single(r => r.TaxScheduleId == 1 && r.JurisdictionCode == "BELL");
            Assert.AreEqual(150m, bellDefault.TaxableSales);
            Assert.AreEqual(16.88m, bellDefault.TaxCollected);
            Assert.AreEqual(2, bellDefault.LineCount);
            Assert.AreEqual("Default", bellDefault.TaxScheduleName);
        }

        /// <summary>Lines with no tax collected count as nontaxable sales in their own group.</summary>
        [TestMethod]
        public void Build_SeparatesTaxableAndNontaxableSales()
        {
            var report = Build(new[]
            {
                Line(3, "", 40m, 0m, null),
                Line(3, "", 10m, 0m, null),
                Line(1, "BELL", 100m, 11.25m)
            });

            var excluded = report.Single(r => r.TaxScheduleId == 3);
            Assert.AreEqual(0m, excluded.TaxableSales);
            Assert.AreEqual(50m, excluded.NontaxableSales);
            Assert.AreEqual(0m, excluded.TaxCollected);
            Assert.AreEqual(string.Empty, excluded.JurisdictionCode);
        }

        /// <summary>A zero-rate row that matched still reports its sales as nontaxable under its jurisdiction.</summary>
        [TestMethod]
        public void Build_MatchedZeroRateIsNontaxable()
        {
            var report = Build(new[] {Line(3, "BELL", 25m, 0m)});

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual("BELL", report[0].JurisdictionCode);
            Assert.AreEqual(25m, report[0].NontaxableSales);
            Assert.AreEqual(0m, report[0].TaxableSales);
        }

        /// <summary>In VAT stores the line total includes tax, so sales are reported net of tax.</summary>
        [TestMethod]
        public void Build_VatStoreReportsSalesNetOfTax()
        {
            var report = Build(new[] {Line(1, "UK", 120m, 20m)}, true);

            Assert.AreEqual(100m, report[0].TaxableSales);
            Assert.AreEqual(20m, report[0].TaxCollected);
        }

        /// <summary>Jurisdiction codes are compared trimmed and case-insensitively, and reported upper case.</summary>
        [TestMethod]
        public void Build_JurisdictionCodeIsTrimmedAndCaseInsensitive()
        {
            var report = Build(new[]
            {
                Line(1, "bell ", 10m, 1m),
                Line(1, " BELL", 10m, 1m)
            });

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual("BELL", report[0].JurisdictionCode);
            Assert.AreEqual(20m, report[0].TaxableSales);
        }

        /// <summary>Rows are ordered by schedule name, then jurisdiction code.</summary>
        [TestMethod]
        public void Build_OrdersByScheduleNameThenJurisdiction()
        {
            var report = Build(new[]
            {
                Line(2, "LOMITA", 1m, 0.1m),
                Line(1, "LOMITA", 1m, 0.1m),
                Line(1, "BELL", 1m, 0.1m)
            });

            CollectionAssert.AreEqual(
                new[] {"Default|BELL", "Default|LOMITA", "Prewritten Software / SaaS|LOMITA"},
                report.Select(r => r.TaxScheduleName + "|" + r.JurisdictionCode).ToArray());
        }

        /// <summary>An unknown schedule keeps its id and gets an empty name; null input gives an empty report.</summary>
        [TestMethod]
        public void Build_HandlesUnknownScheduleAndNullInput()
        {
            var report = Build(new[] {Line(99, "BELL", 5m, 0.5m)});
            Assert.AreEqual(99, report[0].TaxScheduleId);
            Assert.AreEqual(string.Empty, report[0].TaxScheduleName);

            Assert.AreEqual(0, TaxJurisdictionReport.Build((IEnumerable<TaxReportOrder>) null, false, id => null).Count);
        }

        /// <summary>FromDto copies applied tax values, and an omitted (null) value keeps the stored one.</summary>
        /// <remarks>ToDto is not covered here: it reads the ship-from country from the database.</remarks>
        [TestMethod]
        public void LineItem_FromDtoCopiesAppliedTaxAndKeepsOmittedValues()
        {
            var item = new LineItem();
            item.FromDto(new LineItemDTO {TaxJurisdictionCode = "BELL", AppliedTaxId = 42});
            Assert.AreEqual(42L, item.AppliedTaxId);
            Assert.AreEqual("BELL", item.TaxJurisdictionCode);

            item.FromDto(new LineItemDTO());
            Assert.AreEqual(42L, item.AppliedTaxId);
            Assert.AreEqual("BELL", item.TaxJurisdictionCode);

            Assert.IsNull(new LineItemDTO().TaxJurisdictionCode);
            Assert.IsNull(new LineItemDTO().AppliedTaxId);
        }

        /// <summary>Clearing a line's tax values also clears the recorded rate and jurisdiction.</summary>
        [TestMethod]
        public void LineItem_ClearTaxValueClearsAppliedTax()
        {
            var item = new LineItem();
            item.SetAppliedTax(42, "BELL");

            item.ClearTaxValue();

            Assert.IsNull(item.AppliedTaxId);
            Assert.AreEqual(string.Empty, item.TaxJurisdictionCode);
        }
    }
}
