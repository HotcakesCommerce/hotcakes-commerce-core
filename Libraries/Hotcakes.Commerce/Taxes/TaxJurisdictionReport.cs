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

using System;
using System.Collections.Generic;
using System.Linq;
using Hotcakes.Commerce.Orders;

namespace Hotcakes.Commerce.Taxes
{
    /// <summary>
    ///     One row of the tax report: sales and tax for one tax schedule in one jurisdiction.
    /// </summary>
    [Serializable]
    public class TaxJurisdictionReportLine
    {
        /// <summary>Gets or sets the tax schedule id of the grouped lines.</summary>
        public long TaxScheduleId { get; set; }

        /// <summary>Gets or sets the tax schedule name, or an empty string when the schedule is unknown.</summary>
        public string TaxScheduleName { get; set; }

        /// <summary>
        ///     Gets or sets the jurisdiction code (trimmed, upper case) of the applied native tax rate, or an empty
        ///     string when no rate with a jurisdiction code was applied.
        /// </summary>
        public string JurisdictionCode { get; set; }

        /// <summary>Gets or sets the sales, net of tax, of lines that had tax collected.</summary>
        public decimal TaxableSales { get; set; }

        /// <summary>Gets or sets the sales, net of tax, of lines that had no tax collected.</summary>
        public decimal NontaxableSales { get; set; }

        /// <summary>Gets or sets the tax collected on the grouped lines (excluding shipping tax).</summary>
        public decimal TaxCollected { get; set; }

        /// <summary>Gets or sets the number of grouped line items.</summary>
        public int LineCount { get; set; }
    }

    /// <summary>
    ///     Builds the tax report that groups line items by tax schedule and applied jurisdiction code, so merchants
    ///     can map each row to a line of their tax return.
    /// </summary>
    public static class TaxJurisdictionReport
    {
        /// <summary>
        ///     Groups line items by tax schedule and jurisdiction code, ordered by schedule name and then jurisdiction.
        /// </summary>
        /// <param name="items">The line items of the orders to report on; <see langword="null" /> gives an empty report.</param>
        /// <param name="isVat">
        ///     <see langword="true" /> when the store applies VAT rules, so line totals include tax and sales are
        ///     reported net of it.
        /// </param>
        /// <param name="getScheduleName">Returns a schedule's name by id, or <see langword="null" /> when unknown.</param>
        /// <returns>The report rows.</returns>
        public static List<TaxJurisdictionReportLine> Build(IEnumerable<LineItem> items, bool isVat,
            Func<long, string> getScheduleName)
        {
            var rows = new Dictionary<string, TaxJurisdictionReportLine>(StringComparer.Ordinal);
            if (items == null) return new List<TaxJurisdictionReportLine>();

            foreach (var item in items)
            {
                if (item == null) continue;

                var jurisdiction = (item.TaxJurisdictionCode ?? string.Empty).Trim().ToUpperInvariant();
                var key = item.TaxSchedule + "|" + jurisdiction;

                TaxJurisdictionReportLine row;
                if (!rows.TryGetValue(key, out row))
                {
                    row = new TaxJurisdictionReportLine
                    {
                        TaxScheduleId = item.TaxSchedule,
                        TaxScheduleName = (getScheduleName != null ? getScheduleName(item.TaxSchedule) : null) ??
                                          string.Empty,
                        JurisdictionCode = jurisdiction
                    };
                    rows.Add(key, row);
                }

                var sales = isVat ? item.LineTotal - item.TaxPortion : item.LineTotal;
                if (item.TaxPortion != 0)
                    row.TaxableSales += sales;
                else
                    row.NontaxableSales += sales;

                row.TaxCollected += item.TaxPortion;
                row.LineCount++;
            }

            return rows.Values
                .OrderBy(r => r.TaxScheduleName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.TaxScheduleId)
                .ThenBy(r => r.JurisdictionCode, StringComparer.Ordinal)
                .ToList();
        }
    }
}
