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
using Hotcakes.Commerce.Taxes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hotcakes.Commerce.Tests.Taxes
{
    /// <summary>
    ///     Tests CSV export and import parsing/validation of native tax rates (issue #607).
    /// </summary>
    [TestClass]
    public class TaxRateCsvTest
    {
        private static string ValidLocation(string country, string region)
        {
            if (country != "USA" && country != "CAN") return "Unknown country '" + country + "'.";
            if (!string.IsNullOrEmpty(region) && region != "CA" && region != "NY" && region != "ON")
                return "Unknown region '" + region + "'.";
            return null;
        }

        private static TaxRateCsvParseResult Parse(string text, string country = "USA", string region = "CA")
        {
            return TaxRateCsv.Parse(text, country, region, ValidLocation);
        }

        private static Tax Rate(string country, string region, string postal, string city, string code,
            decimal rate, decimal shipping = 0m, bool applyToShipping = false)
        {
            return new Tax
            {
                CountryIsoAlpha3 = country,
                RegionAbbreviation = region,
                PostalCode = postal,
                City = city,
                JurisdictionCode = code,
                Rate = rate,
                ShippingRate = shipping,
                ApplyToShipping = applyToShipping
            };
        }

        /// <summary>Exported rates parse back to the same values.</summary>
        [TestMethod]
        public void Export_RoundTripsThroughParse()
        {
            var rates = new[]
            {
                Rate("USA", "CA", "", "Bell", "BELL", 11.25m, 11.25m, true),
                Rate("USA", "CA", "90201", "", "", 10.25m),
                Rate("USA", "NY", "", "New York, NY", "NYC", 8.875m)
            };

            var csv = TaxRateCsv.Export(rates);
            var result = Parse(csv);

            Assert.AreEqual(0, result.Errors.Count, string.Join("; ", result.Errors.Select(e => e.Message)));
            Assert.AreEqual(3, result.Rates.Count);
            var bell = result.Rates[0];
            Assert.AreEqual("USA", bell.CountryIsoAlpha3);
            Assert.AreEqual("CA", bell.RegionAbbreviation);
            Assert.AreEqual("Bell", bell.City);
            Assert.AreEqual("BELL", bell.JurisdictionCode);
            Assert.AreEqual(11.25m, bell.Rate);
            Assert.AreEqual(11.25m, bell.ShippingRate);
            Assert.IsTrue(bell.ApplyToShipping);
            Assert.AreEqual("90201", result.Rates[1].PostalCode);
            Assert.AreEqual("New York, NY", result.Rates[2].City);
            StringAssert.StartsWith(csv, "Country,Region,PostalCode,City,JurisdictionCode,Rate,ShippingRate,ApplyToShipping");
        }

        /// <summary>
        ///     A country-wide rate (no region) and a rate with many decimals keep their meaning through export and
        ///     import, even though the import defaults name a region; rows in another country never get the default
        ///     region.
        /// </summary>
        [TestMethod]
        public void Export_KeepsCountryWideRatesAndPrecision()
        {
            var csv = TaxRateCsv.Export(new[] { Rate("USA", "", "", "", "", 7.1234567891m) });
            var result = Parse(csv, "USA", "CA");

            Assert.AreEqual(0, result.Errors.Count, string.Join("; ", result.Errors.Select(e => e.Message)));
            Assert.AreEqual("", result.Rates[0].RegionAbbreviation);
            Assert.AreEqual(7.1234567891m, result.Rates[0].Rate);

            var noRegionColumn = Parse("Country,City,Rate\nUSA,Bell,5\nCAN,Toronto,13\n", "USA", "CA");
            Assert.AreEqual(0, noRegionColumn.Errors.Count);
            Assert.AreEqual("CA", noRegionColumn.Rates[0].RegionAbbreviation);
            Assert.AreEqual("", noRegionColumn.Rates[1].RegionAbbreviation);
        }

        /// <summary>
        ///     Tab-separated text pasted from a spreadsheet such as the CDTFA city rate list is accepted: header
        ///     aliases are mapped, unknown columns are ignored, "%" is stripped, and the default country and region
        ///     fill missing columns.
        /// </summary>
        [TestMethod]
        public void Parse_AcceptsCdtfaStyleTabSeparatedPaste()
        {
            var text = "Location\tRate\tCounty\tDistrict Code\r\n" +
                       "Bell\t11.250%\tLos Angeles\tBELL\r\n" +
                       "Lomita\t11.250%\tLos Angeles\tLOM\r\n" +
                       "\r\n";

            var result = Parse(text);

            Assert.AreEqual(0, result.Errors.Count, string.Join("; ", result.Errors.Select(e => e.Message)));
            Assert.AreEqual(2, result.Rates.Count);
            Assert.AreEqual("Bell", result.Rates[0].City);
            Assert.AreEqual(11.25m, result.Rates[0].Rate);
            Assert.AreEqual("USA", result.Rates[0].CountryIsoAlpha3);
            Assert.AreEqual("CA", result.Rates[0].RegionAbbreviation);
            Assert.AreEqual("LOM", result.Rates[1].JurisdictionCode);
            Assert.AreEqual(0m, result.Rates[1].ShippingRate);
            Assert.IsFalse(result.Rates[1].ApplyToShipping);
        }

        /// <summary>Quoted fields may contain commas, quotes and line breaks.</summary>
        [TestMethod]
        public void Parse_HandlesQuotedFields()
        {
            var text = "City,Rate\n\"Ventura, City of\",7.25\n\"The \"\"Quoted\"\" City\",8\n";

            var result = Parse(text);

            Assert.AreEqual(0, result.Errors.Count);
            Assert.AreEqual("Ventura, City of", result.Rates[0].City);
            Assert.AreEqual("The \"Quoted\" City", result.Rates[1].City);
        }

        /// <summary>Invalid values are reported with their line numbers and the rows are not returned.</summary>
        [TestMethod]
        public void Parse_ReportsInvalidValuesWithLineNumbers()
        {
            var text = "Country,Region,City,Rate,ShippingRate,ApplyToShipping\n" +
                       "USA,CA,Bell,abc,0,no\n" +
                       "USA,CA,Lomita,101,0,no\n" +
                       "XXX,CA,Somewhere,5,0,no\n" +
                       "USA,ZZ,Elsewhere,5,0,no\n" +
                       "USA,CA,Downey,5,-1,no\n" +
                       "USA,CA,Norwalk,5,0,maybe\n" +
                       "USA,CA,Whittier,5,0,yes\n";

            var result = Parse(text);

            CollectionAssert.AreEqual(new[] {2, 3, 4, 5, 6, 7}, result.Errors.Select(e => e.LineNumber).ToArray());
            Assert.AreEqual(1, result.Rates.Count);
            Assert.AreEqual("Whittier", result.Rates[0].City);
            Assert.IsTrue(result.Rates[0].ApplyToShipping);
            Assert.IsFalse(result.IsValid);
            StringAssert.Contains(result.Errors[2].Message, "Unknown country 'XXX'");
        }

        /// <summary>Values longer than the database columns are rejected.</summary>
        [TestMethod]
        public void Parse_RejectsValuesLongerThanTheColumns()
        {
            var text = "City,PostalCode,JurisdictionCode,Rate\n" +
                       new string('a', 101) + ",,,5\n" +
                       "Bell," + new string('1', 21) + ",,5\n" +
                       "Bell,,ABCDEFGHIJKLMNOPQRSTU,5\n";

            var result = Parse(text);

            Assert.AreEqual(3, result.Errors.Count);
            Assert.AreEqual(0, result.Rates.Count);
        }

        /// <summary>Two rows for the same location are rejected, comparing city case-insensitively.</summary>
        [TestMethod]
        public void Parse_RejectsDuplicateLocations()
        {
            var text = "City,Rate\nBell,11.25\nbell ,10\n";

            var result = Parse(text);

            Assert.AreEqual(1, result.Errors.Count);
            Assert.AreEqual(3, result.Errors[0].LineNumber);
            StringAssert.Contains(result.Errors[0].Message, "line 2");
        }

        /// <summary>A missing Rate column, missing country, or empty input is an error.</summary>
        [TestMethod]
        public void Parse_RequiresRateColumnCountryAndRows()
        {
            Assert.IsFalse(Parse("City,County\nBell,Los Angeles\n").IsValid);
            Assert.AreEqual(1, Parse("City,County\nBell,Los Angeles\n").Errors[0].LineNumber);

            var noCountry = TaxRateCsv.Parse("City,Rate\nBell,5\n", "", "", ValidLocation);
            Assert.AreEqual(2, noCountry.Errors.Single().LineNumber);

            Assert.IsFalse(Parse("").IsValid);
            Assert.IsFalse(Parse(null).IsValid);
            Assert.IsFalse(Parse("City,Rate\n").IsValid);
        }

        /// <summary>Country and region values from the file override the defaults and are upper-cased.</summary>
        [TestMethod]
        public void Parse_UsesFileCountryAndRegionOverDefaults()
        {
            var result = Parse("Country,State,Zip,Rate\ncan,on,M5V,13\n");

            Assert.AreEqual(0, result.Errors.Count);
            Assert.AreEqual("CAN", result.Rates[0].CountryIsoAlpha3);
            Assert.AreEqual("ON", result.Rates[0].RegionAbbreviation);
            Assert.AreEqual("M5V", result.Rates[0].PostalCode);
        }
    }
}
