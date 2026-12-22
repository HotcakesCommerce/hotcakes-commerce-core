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
using System.Globalization;
using System.Linq;
using System.Text;

namespace Hotcakes.Commerce.Taxes
{
    /// <summary>One problem found while parsing tax rate import text.</summary>
    [Serializable]
    public class TaxRateCsvError
    {
        /// <summary>Gets or sets the 1-based line number of the row (the header is line 1).</summary>
        public int LineNumber { get; set; }

        /// <summary>Gets or sets the description of the problem.</summary>
        public string Message { get; set; }
    }

    /// <summary>The outcome of <see cref="TaxRepository.ImportRates" />.</summary>
    [Serializable]
    public class TaxRateImportSummary
    {
        /// <summary>Gets or sets how many existing rates were deleted (replace mode).</summary>
        public int Deleted { get; set; }

        /// <summary>Gets or sets how many rates were created.</summary>
        public int Created { get; set; }

        /// <summary>Gets or sets how many rates were skipped because an identical rate exists (append mode).</summary>
        public int Skipped { get; set; }

        /// <summary>Gets or sets how many rates could not be saved.</summary>
        public int Failed { get; set; }
    }

    /// <summary>The rates and errors found while parsing tax rate import text.</summary>
    [Serializable]
    public class TaxRateCsvParseResult
    {
        /// <summary>Initializes an empty result.</summary>
        public TaxRateCsvParseResult()
        {
            Rates = new List<Tax>();
            Errors = new List<TaxRateCsvError>();
        }

        /// <summary>Gets the valid rates, in file order. Rows with errors are left out.</summary>
        public List<Tax> Rates { get; private set; }

        /// <summary>Gets the problems found, in file order.</summary>
        public List<TaxRateCsvError> Errors { get; private set; }

        /// <summary>Gets whether the text has at least one rate and no errors, so it can be imported.</summary>
        public bool IsValid
        {
            get { return Errors.Count == 0 && Rates.Count > 0; }
        }

        internal void AddError(int lineNumber, string message)
        {
            Errors.Add(new TaxRateCsvError {LineNumber = lineNumber, Message = message});
        }
    }

    /// <summary>
    ///     Exports native tax rates as CSV and parses CSV or tab-separated text (for example, rows pasted from a
    ///     spreadsheet) into validated rates for import.
    /// </summary>
    /// <remarks>
    ///     Columns are matched by header name, ignoring case, spaces and underscores, so files can use the exported
    ///     names or common alternatives: Country (CountryCode, CountryIsoAlpha3), Region (State, RegionCode,
    ///     RegionAbbreviation), PostalCode (Zip, ZipCode, PostCode), City (Location), JurisdictionCode (Jurisdiction,
    ///     DistrictCode, Code), Rate (TaxRate, CombinedRate), ShippingRate, ApplyToShipping (AppliesToShipping).
    ///     Other columns, such as County, are ignored. Only Rate is required; Country and Region fall back to the
    ///     supplied defaults when the column is missing or empty. Rates may end with "%".
    /// </remarks>
    public static class TaxRateCsv
    {
        /// <summary>The column headers written by <see cref="Export" />.</summary>
        public static readonly string[] ExportColumns =
        {
            "Country", "Region", "PostalCode", "City", "JurisdictionCode", "Rate", "ShippingRate", "ApplyToShipping"
        };

        /// <summary>The maximum stored length of a postal code.</summary>
        public const int PostalCodeMaxLength = 20;

        /// <summary>The maximum stored length of a city.</summary>
        public const int CityMaxLength = 100;

        /// <summary>The maximum stored length of a jurisdiction code.</summary>
        public const int JurisdictionCodeMaxLength = 20;

        private const int RegionMaxLength = 255;

        private enum Field
        {
            Country,
            Region,
            PostalCode,
            City,
            JurisdictionCode,
            Rate,
            ShippingRate,
            ApplyToShipping
        }

        private static readonly Dictionary<string, Field> HeaderAliases =
            new Dictionary<string, Field>(StringComparer.OrdinalIgnoreCase)
            {
                {"country", Field.Country},
                {"countrycode", Field.Country},
                {"countryisoalpha3", Field.Country},
                {"region", Field.Region},
                {"state", Field.Region},
                {"regioncode", Field.Region},
                {"regionabbreviation", Field.Region},
                {"postalcode", Field.PostalCode},
                {"zip", Field.PostalCode},
                {"zipcode", Field.PostalCode},
                {"postcode", Field.PostalCode},
                {"city", Field.City},
                {"location", Field.City},
                {"jurisdictioncode", Field.JurisdictionCode},
                {"jurisdiction", Field.JurisdictionCode},
                {"districtcode", Field.JurisdictionCode},
                {"code", Field.JurisdictionCode},
                {"rate", Field.Rate},
                {"taxrate", Field.Rate},
                {"combinedrate", Field.Rate},
                {"shippingrate", Field.ShippingRate},
                {"applytoshipping", Field.ApplyToShipping},
                {"appliestoshipping", Field.ApplyToShipping}
            };

        /// <summary>Writes rates as CSV with the <see cref="ExportColumns" /> header.</summary>
        /// <param name="rates">The rates to write; <see langword="null" /> writes only the header.</param>
        /// <returns>The CSV text, with CRLF line endings.</returns>
        public static string Export(IEnumerable<Tax> rates)
        {
            var sb = new StringBuilder();
            WriteRow(sb, ExportColumns);

            if (rates != null)
            {
                foreach (var rate in rates)
                {
                    if (rate == null) continue;
                    WriteRow(sb, new[]
                    {
                        rate.CountryIsoAlpha3,
                        rate.RegionAbbreviation,
                        rate.PostalCode,
                        rate.City,
                        rate.JurisdictionCode,
                        FormatRate(rate.Rate),
                        FormatRate(rate.ShippingRate),
                        rate.ApplyToShipping ? "Yes" : "No"
                    });
                }
            }

            return sb.ToString();
        }

        /// <summary>Parses and validates CSV or tab-separated rate text.</summary>
        /// <param name="text">The text; the first non-empty line is the header. A tab in it selects tab separation.</param>
        /// <param name="defaultCountryIsoAlpha3">The country used when a row has none.</param>
        /// <param name="defaultRegionAbbreviation">
        ///     The region used when the text has no Region column, for rows in the default country; empty means all
        ///     regions. An empty Region cell always means all regions.
        /// </param>
        /// <param name="validateLocation">
        ///     Returns an error message for an unknown country or region (country, region), or <see langword="null" />
        ///     when valid. May be <see langword="null" /> to skip the check.
        /// </param>
        /// <returns>The valid rates and the errors found. Rate ids, store ids and schedule ids are not set.</returns>
        public static TaxRateCsvParseResult Parse(string text, string defaultCountryIsoAlpha3,
            string defaultRegionAbbreviation, Func<string, string, string> validateLocation)
        {
            var result = new TaxRateCsvParseResult();
            var records = ReadRecords(text ?? string.Empty);

            var headerIndex = records.FindIndex(r => !IsBlank(r.Fields));
            if (headerIndex < 0)
            {
                result.AddError(1, "The import text is empty.");
                return result;
            }

            var header = records[headerIndex];
            var columns = MapColumns(header.Fields);
            if (!columns.ContainsKey(Field.Rate))
            {
                result.AddError(header.LineNumber, "A Rate column is required.");
                return result;
            }

            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (var i = headerIndex + 1; i < records.Count; i++)
            {
                var record = records[i];
                if (IsBlank(record.Fields)) continue;

                var line = record.LineNumber;
                var errorCount = result.Errors.Count;

                var country = Value(record, columns, Field.Country).ToUpperInvariant();
                if (country.Length == 0) country = (defaultCountryIsoAlpha3 ?? string.Empty).Trim().ToUpperInvariant();

                // An empty Region cell means all regions (that is how Export writes such rates). The default
                // region applies only when the text has no Region column and the row is in the default country.
                var region = Value(record, columns, Field.Region).ToUpperInvariant();
                if (!columns.ContainsKey(Field.Region) && string.Equals(country,
                        (defaultCountryIsoAlpha3 ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
                    region = (defaultRegionAbbreviation ?? string.Empty).Trim().ToUpperInvariant();

                var postalCode = Value(record, columns, Field.PostalCode);
                var city = Value(record, columns, Field.City);
                var jurisdictionCode = Value(record, columns, Field.JurisdictionCode);

                if (country.Length == 0)
                {
                    result.AddError(line, "A country is required.");
                }
                else if (validateLocation != null)
                {
                    var locationError = validateLocation(country, region);
                    if (!string.IsNullOrEmpty(locationError)) result.AddError(line, locationError);
                }

                if (region.Length > RegionMaxLength)
                    result.AddError(line, "Region is longer than " + RegionMaxLength + " characters.");
                if (postalCode.Length > PostalCodeMaxLength)
                    result.AddError(line, "Postal code is longer than " + PostalCodeMaxLength + " characters.");
                if (city.Length > CityMaxLength)
                    result.AddError(line, "City is longer than " + CityMaxLength + " characters.");
                if (jurisdictionCode.Length > JurisdictionCodeMaxLength)
                    result.AddError(line,
                        "Jurisdiction code is longer than " + JurisdictionCodeMaxLength + " characters.");

                decimal rate;
                if (!TryParseRate(Value(record, columns, Field.Rate), out rate))
                    result.AddError(line, "Rate must be a number from 0 to 100.");

                decimal shippingRate = 0m;
                var shippingText = Value(record, columns, Field.ShippingRate);
                if (shippingText.Length > 0 && !TryParseRate(shippingText, out shippingRate))
                    result.AddError(line, "Shipping rate must be a number from 0 to 100.");

                bool applyToShipping;
                if (!TryParseBool(Value(record, columns, Field.ApplyToShipping), out applyToShipping))
                    result.AddError(line, "Apply to shipping must be Yes or No.");

                var key = string.Join("|", country, region, postalCode, city);
                int firstLine;
                if (seen.TryGetValue(key, out firstLine))
                    result.AddError(line, "Duplicates the location on line " + firstLine + ".");
                else
                    seen.Add(key, line);

                if (result.Errors.Count > errorCount) continue;

                result.Rates.Add(new Tax
                {
                    CountryIsoAlpha3 = country,
                    RegionAbbreviation = region,
                    PostalCode = postalCode,
                    City = city,
                    JurisdictionCode = jurisdictionCode,
                    Rate = rate,
                    ShippingRate = shippingRate,
                    ApplyToShipping = applyToShipping
                });
            }

            if (result.Rates.Count == 0 && result.Errors.Count == 0)
                result.AddError(header.LineNumber, "The import text has no rate rows.");

            return result;
        }

        #region Implementation

        private class Record
        {
            public int LineNumber;
            public List<string> Fields;
        }

        private static Dictionary<Field, int> MapColumns(List<string> headerFields)
        {
            var columns = new Dictionary<Field, int>();
            for (var i = 0; i < headerFields.Count; i++)
            {
                var name = new string(headerFields[i].Where(c => !char.IsWhiteSpace(c) && c != '_').ToArray());
                Field field;
                if (HeaderAliases.TryGetValue(name, out field) && !columns.ContainsKey(field))
                    columns.Add(field, i);
            }
            return columns;
        }

        private static string Value(Record record, Dictionary<Field, int> columns, Field field)
        {
            int index;
            if (!columns.TryGetValue(field, out index) || index >= record.Fields.Count) return string.Empty;
            return (record.Fields[index] ?? string.Empty).Trim();
        }

        private static bool IsBlank(List<string> fields)
        {
            return fields.All(f => string.IsNullOrWhiteSpace(f));
        }

        private static bool TryParseRate(string text, out decimal rate)
        {
            text = (text ?? string.Empty).Trim();
            if (text.EndsWith("%")) text = text.Substring(0, text.Length - 1).Trim();

            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out rate) &&
                   rate >= 0m && rate <= 100m;
        }

        private static bool TryParseBool(string text, out bool value)
        {
            switch ((text ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "":
                case "no":
                case "n":
                case "false":
                case "0":
                    value = false;
                    return true;
                case "yes":
                case "y":
                case "true":
                case "1":
                    value = true;
                    return true;
                default:
                    value = false;
                    return false;
            }
        }

        private static string FormatRate(decimal rate)
        {
            return rate.ToString("0.##########", CultureInfo.InvariantCulture);
        }

        private static void WriteRow(StringBuilder sb, IEnumerable<string> fields)
        {
            sb.Append(string.Join(",", fields.Select(Quote)));
            sb.Append("\r\n");
        }

        private static string Quote(string field)
        {
            field = field ?? string.Empty;
            if (field.IndexOfAny(new[] {',', '"', '\r', '\n', '\t'}) < 0) return field;
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }

        /// <summary>Splits text into records, honoring quoted fields that contain separators or line breaks.</summary>
        private static List<Record> ReadRecords(string text)
        {
            var records = new List<Record>();

            var firstLineEnd = text.IndexOfAny(new[] {'\r', '\n'});
            var firstLine = firstLineEnd < 0 ? text : text.Substring(0, firstLineEnd);
            var separator = firstLine.IndexOf('\t') >= 0 ? '\t' : ',';

            var line = 1;
            var fields = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;
            var record = new Record {LineNumber = line, Fields = fields};

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        if (c == '\n') line++;
                        field.Append(c);
                    }
                    continue;
                }

                if (c == '"' && field.Length == 0)
                {
                    inQuotes = true;
                }
                else if (c == separator)
                {
                    fields.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    fields.Add(field.ToString());
                    field.Clear();
                    records.Add(record);

                    line++;
                    fields = new List<string>();
                    record = new Record {LineNumber = line, Fields = fields};
                }
                else
                {
                    field.Append(c);
                }
            }

            if (field.Length > 0 || fields.Count > 0)
            {
                fields.Add(field.ToString());
                records.Add(record);
            }

            return records;
        }

        #endregion
    }
}
