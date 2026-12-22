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

namespace Hotcakes.Commerce.Taxes
{
    /// <summary>The kinds of customer tax exemption certificates the native tax engine applies.</summary>
    /// <remarks>The numeric values are stored in the database; do not renumber them.</remarks>
    public enum TaxExemptionCertificateType
    {
        /// <summary>A resale certificate: covered lines are not taxed.</summary>
        Resale = 1,

        /// <summary>
        ///     An out-of-state use certificate, such as California's CDTFA-230-DPO for digital products used only
        ///     outside the state: covered lines are not taxed.
        /// </summary>
        OutOfStateUse = 2,

        /// <summary>
        ///     A multiple points of use certificate, such as California's CDTFA-230-MPU: only
        ///     <see cref="TaxExemptionCertificate.TaxablePercent" /> of each covered line is taxed.
        /// </summary>
        MultiplePointsOfUse = 3,

        /// <summary>A direct payment certificate: the purchaser self-assesses, so covered lines are not taxed.</summary>
        DirectPayment = 4
    }

    /// <summary>A customer's tax exemption certificate, kept per store and applied by the native tax engine.</summary>
    [Serializable]
    public class TaxExemptionCertificate
    {
        /// <summary>The longest certificate number that can be stored.</summary>
        public const int CertificateNumberMaxLength = 100;

        /// <summary>The longest customer identifier that can be stored.</summary>
        public const int UserIdMaxLength = 50;

        /// <summary>The earliest date that can be stored (the SQL Server <c>datetime</c> minimum is 1753-01-01).</summary>
        public static readonly DateTime MinimumDate = new DateTime(1900, 1, 1);

        /// <summary>Initializes an unsaved resale certificate that covers every tax schedule.</summary>
        public TaxExemptionCertificate()
        {
            Id = 0;
            StoreId = 0;
            UserId = string.Empty;
            CertificateType = TaxExemptionCertificateType.Resale;
            CertificateNumber = string.Empty;
            TaxScheduleIds = new List<long>();
            LastUpdatedUtc = DateTime.UtcNow;
        }

        /// <summary>Gets or sets the database identifier; 0 until the certificate is saved.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the store that owns the certificate. The repository sets it to the current store.</summary>
        public long StoreId { get; set; }

        /// <summary>Gets or sets the customer account identifier (<c>CustomerAccount.Bvin</c>).</summary>
        public string UserId { get; set; }

        /// <summary>Gets or sets the kind of certificate.</summary>
        public TaxExemptionCertificateType CertificateType { get; set; }

        /// <summary>Gets or sets the certificate, permit, or seller's permit number shown on the certificate.</summary>
        public string CertificateNumber { get; set; }

        /// <summary>Gets or sets the first day the certificate applies, or <see langword="null" /> for no start date.</summary>
        /// <remarks>Only the date part is used.</remarks>
        public DateTime? IssueDateUtc { get; set; }

        /// <summary>Gets or sets the last day the certificate applies, or <see langword="null" /> when it does not expire.</summary>
        /// <remarks>Only the date part is used; the certificate still applies on this day.</remarks>
        public DateTime? ExpirationDateUtc { get; set; }

        /// <summary>Gets or sets the tax schedules the certificate covers; an empty list covers all of them.</summary>
        public List<long> TaxScheduleIds { get; set; }

        /// <summary>
        ///     Gets or sets the taxable share in percent (0 to 100) for a
        ///     <see cref="TaxExemptionCertificateType.MultiplePointsOfUse" /> certificate, such as the California share.
        ///     Not used by the other types.
        /// </summary>
        public decimal? TaxablePercent { get; set; }

        /// <summary>Gets or sets when the certificate was last saved, in UTC.</summary>
        public DateTime LastUpdatedUtc { get; set; }

        /// <summary>Gets the share of a covered line that is still taxed: 0 for a full exemption, up to 1 for MPU.</summary>
        public decimal TaxableFraction
        {
            get
            {
                if (CertificateType != TaxExemptionCertificateType.MultiplePointsOfUse) return 0m;
                var percent = TaxablePercent ?? 100m;
                if (percent < 0m) percent = 0m;
                if (percent > 100m) percent = 100m;
                return percent / 100m;
            }
        }

        /// <summary>Determines whether the certificate applies on a date (inclusive of its issue and expiration days).</summary>
        /// <param name="date">The date of the sale in the store's time zone; only the date part is used.</param>
        /// <returns><see langword="true" /> when the date is within the certificate's dates.</returns>
        public bool IsValidOn(DateTime date)
        {
            date = date.Date;
            if (IssueDateUtc.HasValue && IssueDateUtc.Value.Date > date) return false;
            if (ExpirationDateUtc.HasValue && ExpirationDateUtc.Value.Date < date) return false;
            return true;
        }

        /// <summary>Determines whether the certificate covers lines of a tax schedule.</summary>
        /// <param name="taxScheduleId">The line's tax schedule.</param>
        /// <returns><see langword="true" /> when the certificate covers all schedules or lists this one.</returns>
        public bool Covers(long taxScheduleId)
        {
            return TaxScheduleIds == null || TaxScheduleIds.Count == 0 || TaxScheduleIds.Contains(taxScheduleId);
        }

        /// <summary>Lists what prevents the certificate from being saved.</summary>
        /// <returns>The problems found; empty when the certificate can be saved.</returns>
        public List<TaxExemptionCertificateProblem> Validate()
        {
            var problems = new List<TaxExemptionCertificateProblem>();

            if (string.IsNullOrWhiteSpace(UserId) || UserId.Trim().Length > UserIdMaxLength)
                problems.Add(TaxExemptionCertificateProblem.MissingCustomer);
            if (!Enum.IsDefined(typeof (TaxExemptionCertificateType), CertificateType))
                problems.Add(TaxExemptionCertificateProblem.UnknownType);
            if (string.IsNullOrWhiteSpace(CertificateNumber))
                problems.Add(TaxExemptionCertificateProblem.MissingNumber);
            else if (CertificateNumber.Trim().Length > CertificateNumberMaxLength)
                problems.Add(TaxExemptionCertificateProblem.NumberTooLong);
            if (CertificateType == TaxExemptionCertificateType.MultiplePointsOfUse &&
                (!TaxablePercent.HasValue || TaxablePercent.Value < 0m || TaxablePercent.Value > 100m))
                problems.Add(TaxExemptionCertificateProblem.InvalidTaxablePercent);
            if ((IssueDateUtc.HasValue && IssueDateUtc.Value.Date < MinimumDate) ||
                (ExpirationDateUtc.HasValue && ExpirationDateUtc.Value.Date < MinimumDate))
                problems.Add(TaxExemptionCertificateProblem.DateOutOfRange);
            if (IssueDateUtc.HasValue && ExpirationDateUtc.HasValue &&
                ExpirationDateUtc.Value.Date < IssueDateUtc.Value.Date)
                problems.Add(TaxExemptionCertificateProblem.ExpiresBeforeIssue);

            return problems;
        }

        /// <summary>Formats tax schedule ids for storage, for example <c>3,7</c>.</summary>
        /// <param name="ids">The ids; <see langword="null" /> or empty means all schedules.</param>
        /// <returns>The distinct ids in ascending order, separated by commas.</returns>
        public static string FormatScheduleIds(IEnumerable<long> ids)
        {
            if (ids == null) return string.Empty;
            return string.Join(",", ids.Distinct().OrderBy(i => i));
        }

        /// <summary>Reads tax schedule ids written by <see cref="FormatScheduleIds" />; invalid parts are ignored.</summary>
        /// <param name="value">The stored text.</param>
        /// <returns>The ids; empty when the text is empty.</returns>
        public static List<long> ParseScheduleIds(string value)
        {
            var result = new List<long>();
            if (string.IsNullOrWhiteSpace(value)) return result;

            foreach (var part in value.Split(','))
            {
                long id;
                if (long.TryParse(part.Trim(), out id) && !result.Contains(id)) result.Add(id);
            }

            return result;
        }
    }

    /// <summary>A reason a <see cref="TaxExemptionCertificate" /> cannot be saved.</summary>
    public enum TaxExemptionCertificateProblem
    {
        /// <summary>The customer identifier is missing or too long.</summary>
        MissingCustomer,

        /// <summary>The certificate type is not one of <see cref="TaxExemptionCertificateType" />.</summary>
        UnknownType,

        /// <summary>The certificate number is missing.</summary>
        MissingNumber,

        /// <summary>The certificate number is longer than <see cref="TaxExemptionCertificate.CertificateNumberMaxLength" />.</summary>
        NumberTooLong,

        /// <summary>A multiple points of use certificate needs a taxable percent from 0 to 100.</summary>
        InvalidTaxablePercent,

        /// <summary>The expiration date is before the issue date.</summary>
        ExpiresBeforeIssue,

        /// <summary>A date is before <see cref="TaxExemptionCertificate.MinimumDate" />.</summary>
        DateOutOfRange
    }
}
