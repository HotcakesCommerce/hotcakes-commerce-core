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
using Hotcakes.Commerce.Membership;
using Hotcakes.Web.Geography;

namespace Hotcakes.Commerce.Taxes
{
    /// <summary>
    /// Chooses the address used to look up native tax rates for one order line.
    /// </summary>
    /// <remarks>
    /// Non-shipping (digital) lines use the first usable address in this order: the order's billing
    /// address, the order's shipping address, the customer's saved billing address, and the customer's
    /// saved shipping address. This follows the purchaser-address priority that California SB 122 uses
    /// for digital products, except for the payment instrument's mailing address, which Hotcakes does
    /// not have. Shipping lines always use the order's shipping address. An address is usable when it
    /// resolves to a country.
    /// </remarks>
    public static class TaxAddressSelector
    {
        /// <summary>Selects the taxation address for one order line.</summary>
        /// <param name="isNonShipping">Whether the line is a non-shipping (for example, digital) line.</param>
        /// <param name="billingAddress">The order's billing address; may be <see langword="null"/>.</param>
        /// <param name="shippingAddress">The order's shipping address; may be <see langword="null"/>.</param>
        /// <param name="getCustomerAddresses">
        /// Returns the customer's saved addresses in priority order (billing, then shipping), or
        /// <see langword="null"/> for guests. It is called only when neither order address is usable, so
        /// callers can defer the customer lookup. See <see cref="SavedAddresses"/>.
        /// </param>
        /// <returns>The address to tax by, or <see langword="null"/> when no usable address exists.</returns>
        public static IAddress Select(bool isNonShipping, IAddress billingAddress, IAddress shippingAddress,
            Func<IEnumerable<IAddress>> getCustomerAddresses)
        {
            if (!isNonShipping)
                return IsUsable(shippingAddress) ? shippingAddress : null;

            if (IsUsable(billingAddress))
                return billingAddress;
            if (IsUsable(shippingAddress))
                return shippingAddress;

            var saved = getCustomerAddresses != null ? getCustomerAddresses() : null;
            if (saved == null)
                return null;

            foreach (var address in saved)
            {
                if (IsUsable(address))
                    return address;
            }

            return null;
        }

        /// <summary>Gets a customer's saved addresses in tax fallback order.</summary>
        /// <param name="customer">The customer account, or <see langword="null"/> for guests.</param>
        /// <returns>The saved billing and shipping addresses, or <see langword="null"/> for guests.</returns>
        public static IEnumerable<IAddress> SavedAddresses(CustomerAccount customer)
        {
            if (customer == null)
                return null;

            return new IAddress[] { customer.BillingAddress, customer.ShippingAddress };
        }

        private static bool IsUsable(IAddress address)
        {
            return address != null && address.CountryData != null;
        }
    }
}
