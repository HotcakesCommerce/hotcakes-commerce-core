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

namespace Hotcakes.Commerce.Taxes
{
    /// <summary>
    ///     Spreads order-level discounts over taxable line items the same way native tax calculation does, so tax
    ///     reports use the same taxable amounts the tax was calculated on.
    /// </summary>
    public static class TaxDiscountAllocation
    {
        /// <summary>
        ///     Gets whether a line shares in order-level discounts: it is not tax exempt and has a tax schedule that
        ///     exists in the store.
        /// </summary>
        /// <param name="item">The line item.</param>
        /// <param name="scheduleExists">Returns whether a tax schedule id exists in the current store.</param>
        /// <returns><see langword="true" /> when the line's taxable amount includes its share of order discounts.</returns>
        public static bool SharesOrderDiscount(ITaxable item, Func<long, bool> scheduleExists)
        {
            return item != null && !item.IsTaxExempt && item.TaxSchedule != -1 &&
                   scheduleExists != null && scheduleExists(item.TaxSchedule);
        }

        /// <summary>
        ///     Gets the order discount per unit: the total order discount divided by the quantity of lines that share
        ///     in it (see <see cref="SharesOrderDiscount" />).
        /// </summary>
        /// <param name="items">The order's line items.</param>
        /// <param name="totalOrderDiscounts">The order's total order-level discounts (usually negative).</param>
        /// <param name="scheduleExists">Returns whether a tax schedule id exists in the current store.</param>
        /// <returns>The discount per unit, or 0 when there is no discount or no sharing quantity.</returns>
        public static decimal PerUnitOrderDiscount(IEnumerable<ITaxable> items, decimal totalOrderDiscounts,
            Func<long, bool> scheduleExists)
        {
            if (totalOrderDiscounts == 0 || items == null) return 0m;

            decimal qty = 0;
            foreach (var item in items)
            {
                if (SharesOrderDiscount(item, scheduleExists)) qty += item.Quantity;
            }

            return qty != 0 ? totalOrderDiscounts / qty : 0m;
        }
    }
}
