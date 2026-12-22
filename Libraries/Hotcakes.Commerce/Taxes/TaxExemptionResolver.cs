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
using Hotcakes.Commerce.Common;
using Hotcakes.Commerce.Orders;

namespace Hotcakes.Commerce.Taxes
{
    /// <summary>Chooses the exemption certificate that applies to a taxed line and records it on the line.</summary>
    public static class TaxExemptionResolver
    {
        /// <summary>The line custom property (developer id <c>hcc</c>) holding the applied certificate's id.</summary>
        public const string LineCertificateIdKey = "taxexemptioncertificateid";

        /// <summary>The line custom property (developer id <c>hcc</c>) holding the applied certificate's number.</summary>
        public const string LineCertificateNumberKey = "taxexemptioncertificatenumber";

        /// <summary>
        ///     Selects the certificate for a line: valid on the sale date and covering the line's tax schedule. A full
        ///     exemption wins over a multiple points of use certificate; between those, the lowest taxable share wins,
        ///     then the oldest certificate.
        /// </summary>
        /// <param name="certificates">The customer's certificates in the current store.</param>
        /// <param name="taxScheduleId">The line's tax schedule.</param>
        /// <param name="saleDate">The date of the sale in the store's time zone.</param>
        /// <returns>The certificate to apply, or <see langword="null" /> when none applies.</returns>
        public static TaxExemptionCertificate Select(IEnumerable<TaxExemptionCertificate> certificates,
            long taxScheduleId, DateTime saleDate)
        {
            if (certificates == null) return null;

            return certificates
                .Where(c => c != null && c.IsValidOn(saleDate) && c.Covers(taxScheduleId))
                .OrderBy(c => c.TaxableFraction)
                .ThenBy(c => c.Id)
                .FirstOrDefault();
        }

        /// <summary>Records the applied certificate on a line, or removes a previous record when none applies.</summary>
        /// <param name="lineItem">The line; ignored when <see langword="null" />.</param>
        /// <param name="certificate">The applied certificate, or <see langword="null" />.</param>
        public static void RecordOnLine(LineItem lineItem, TaxExemptionCertificate certificate)
        {
            if (lineItem == null) return;

            if (certificate == null)
            {
                lineItem.CustomPropertyRemove(Constants.HCC_KEY, LineCertificateIdKey);
                lineItem.CustomPropertyRemove(Constants.HCC_KEY, LineCertificateNumberKey);
                return;
            }

            lineItem.CustomPropertySet(Constants.HCC_KEY, LineCertificateIdKey,
                certificate.Id.ToString(CultureInfo.InvariantCulture));
            lineItem.CustomPropertySet(Constants.HCC_KEY, LineCertificateNumberKey,
                (certificate.CertificateNumber ?? string.Empty).Trim());
        }

        /// <summary>Gets the certificate number recorded on a line by <see cref="RecordOnLine" />.</summary>
        /// <param name="lineItem">The line.</param>
        /// <returns>The number, or an empty string when no certificate was applied.</returns>
        public static string RecordedCertificateNumber(LineItem lineItem)
        {
            if (lineItem == null) return string.Empty;
            return lineItem.CustomPropertyGet(Constants.HCC_KEY, LineCertificateNumberKey) ?? string.Empty;
        }
    }
}
