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
using Hotcakes.Commerce.Taxes;
using Hotcakes.Web.Geography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hotcakes.Commerce.Tests.Taxes
{
    /// <summary>
    /// Covers the native tax address fallback in <see cref="TaxAddressSelector"/> (issue #604).
    /// </summary>
    [TestClass]
    public class TaxAddressSelectorTest
    {
        private readonly IAddress _billing = Usable("billing");
        private readonly IAddress _shipping = Usable("shipping");
        private readonly IAddress _savedBilling = Usable("saved billing");
        private readonly IAddress _savedShipping = Usable("saved shipping");
        private readonly IAddress _noCountry = new TestAddress { Street = "no country" };

        [TestMethod]
        public void NonShippingLineUsesBillingAddress()
        {
            var lookups = 0;
            var result = TaxAddressSelector.Select(true, _billing, _shipping, () => { lookups++; return Saved(); });

            Assert.AreSame(_billing, result);
            Assert.AreEqual(0, lookups, "The customer lookup must not run when the billing address is usable.");
        }

        [TestMethod]
        public void NonShippingLineFallsBackToShippingAddress()
        {
            Assert.AreSame(_shipping, TaxAddressSelector.Select(true, _noCountry, _shipping, Saved));
            Assert.AreSame(_shipping, TaxAddressSelector.Select(true, null, _shipping, Saved));
        }

        [TestMethod]
        public void NonShippingLineFallsBackToSavedBillingAddress()
        {
            Assert.AreSame(_savedBilling, TaxAddressSelector.Select(true, _noCountry, null, Saved));
        }

        [TestMethod]
        public void NonShippingLineFallsBackToSavedShippingAddress()
        {
            var result = TaxAddressSelector.Select(true, null, _noCountry,
                () => new[] { _noCountry, _savedShipping });

            Assert.AreSame(_savedShipping, result);
        }

        [TestMethod]
        public void NonShippingLineWithoutUsableAddressReturnsNull()
        {
            Assert.IsNull(TaxAddressSelector.Select(true, null, null, () => null));
            Assert.IsNull(TaxAddressSelector.Select(true, _noCountry, _noCountry, () => new[] { _noCountry, null }));
            Assert.IsNull(TaxAddressSelector.Select(true, null, null, null));
        }

        [TestMethod]
        public void ShippingLineUsesShippingAddressOnly()
        {
            var lookups = 0;

            Assert.AreSame(_shipping, TaxAddressSelector.Select(false, _billing, _shipping, Saved));
            Assert.IsNull(TaxAddressSelector.Select(false, _billing, null, () => { lookups++; return Saved(); }));
            Assert.IsNull(TaxAddressSelector.Select(false, _billing, _noCountry, Saved));
            Assert.AreEqual(0, lookups, "Shipping lines must not fall back to saved addresses.");
        }

        [TestMethod]
        public void SavedAddressesIsNullForGuests()
        {
            Assert.IsNull(TaxAddressSelector.SavedAddresses(null));
        }

        private IEnumerable<IAddress> Saved()
        {
            return new[] { _savedBilling, _savedShipping };
        }

        private static IAddress Usable(string street)
        {
            return new TestAddress { Street = street, Country = new TestCountry { IsoAlpha3 = "USA" } };
        }

        private class TestAddress : IAddress
        {
            public TestCountry Country { get; set; }
            public string Street { get; set; }
            public string Street2 { get; set; }
            public string City { get; set; }
            public string RegionBvin { get; set; }
            public IRegion RegionData { get { return null; } }
            public string PostalCode { get; set; }
            public string CountryBvin { get; set; }
            public ICountry CountryData { get { return Country; } }
        }

        private class TestCountry : ICountry
        {
            public string Bvin { get; set; }
            public string CultureCode { get; set; }
            public string SystemName { get; set; }
            public string IsoCode { get; set; }
            public string IsoAlpha3 { get; set; }
            public string IsoNumeric { get; set; }
            public string PostalCodeValidationRegex { get; set; }
            public string DisplayName { get; set; }
        }
    }
}
