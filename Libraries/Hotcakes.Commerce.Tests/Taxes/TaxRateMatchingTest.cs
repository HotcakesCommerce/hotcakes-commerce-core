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
using Hotcakes.Commerce.Data.EF;
using Hotcakes.Commerce.Taxes;
using Hotcakes.Web.Geography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hotcakes.Commerce.Tests.Taxes
{
    /// <summary>
    /// Covers native tax rate selection in <see cref="TaxRepository.SelectMostSpecificMatch"/> (issue #603).
    /// </summary>
    [TestClass]
    public class TaxRateMatchingTest
    {
        private const string California = "CA-REGION";
        private const string Oregon = "OR-REGION";

        [TestMethod]
        public void PostalCodeRateWinsOverStatewideRate()
        {
            var best = TaxRepository.SelectMostSpecificMatch(CaliforniaRates(), Address(California, "90201"));

            Assert.IsNotNull(best);
            Assert.AreEqual(2, best.Id);
            Assert.AreEqual(11.25m, best.Rate);
        }

        [TestMethod]
        public void StatewideRateAppliesWhenNoPostalCodeMatches()
        {
            var best = TaxRepository.SelectMostSpecificMatch(CaliforniaRates(), Address(California, "94105"));

            Assert.AreEqual(1, best.Id);
        }

        [TestMethod]
        public void CountryRateAppliesWhenNoRegionMatches()
        {
            var best = TaxRepository.SelectMostSpecificMatch(CaliforniaRates(), Address(Oregon, "97201"));

            Assert.AreEqual(3, best.Id);
        }

        [TestMethod]
        public void PostalCodeRateWithoutRegionWinsOverRegionRate()
        {
            var rates = new List<hcc_Taxes>
            {
                Rate(10, California, "", 7.25m),
                Rate(11, "", "90201", 9.5m)
            };

            var best = TaxRepository.SelectMostSpecificMatch(rates, Address(California, "90201"));

            Assert.AreEqual(11, best.Id);
        }

        [TestMethod]
        public void EqualSpecificityIsResolvedByLowestId()
        {
            var rates = new List<hcc_Taxes>
            {
                Rate(21, California, "90201", 11.25m),
                Rate(20, California, "90201", 10.25m)
            };

            var best = TaxRepository.SelectMostSpecificMatch(rates, Address(California, "90201"));

            Assert.AreEqual(20, best.Id);
        }

        [TestMethod]
        public void MatchingIsCaseInsensitive()
        {
            var rates = new List<hcc_Taxes> { Rate(30, "ca-region", "90201", 11.25m, "usa") };

            var best = TaxRepository.SelectMostSpecificMatch(rates, Address(California, "90201"));

            Assert.AreEqual(30, best.Id);
        }

        [TestMethod]
        public void ReturnsNullWhenNothingMatches()
        {
            var rates = new List<hcc_Taxes> { Rate(40, California, "", 7.25m, "CAN") };

            Assert.IsNull(TaxRepository.SelectMostSpecificMatch(rates, Address(California, "90201")));
            Assert.IsNull(TaxRepository.SelectMostSpecificMatch(rates, new TestAddress()));
            Assert.IsNull(TaxRepository.SelectMostSpecificMatch(rates, null));
        }

        private static List<hcc_Taxes> CaliforniaRates()
        {
            return new List<hcc_Taxes>
            {
                Rate(1, California, "", 7.25m),
                Rate(2, California, "90201", 11.25m),
                Rate(3, "", "", 0m)
            };
        }

        private static hcc_Taxes Rate(long id, string region, string postalCode, decimal rate, string country = "USA")
        {
            return new hcc_Taxes
            {
                Id = id,
                StoreId = 1,
                TaxScheduleId = 1,
                CountryName = country,
                RegionName = region,
                PostalCode = postalCode,
                Rate = rate
            };
        }

        private static TestAddress Address(string region, string postalCode)
        {
            return new TestAddress
            {
                RegionBvin = region,
                PostalCode = postalCode,
                Country = new TestCountry { IsoAlpha3 = "USA" }
            };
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
