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
using Hotcakes.Commerce.Common;
using Hotcakes.Commerce.Orders;
using Hotcakes.Commerce.Taxes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hotcakes.Commerce.Tests.Taxes
{
    /// <summary>Tests for customer tax exemption certificates and how one is chosen for a taxed line (#610).</summary>
    [TestClass]
    public class TaxExemptionCertificateTest
    {
        private static readonly DateTime SaleDate = new DateTime(2027, 3, 15, 18, 30, 0, DateTimeKind.Utc);

        private static TaxExemptionCertificate Certificate(long id, TaxExemptionCertificateType type,
            decimal? taxablePercent = null, DateTime? issue = null, DateTime? expiration = null,
            params long[] scheduleIds)
        {
            return new TaxExemptionCertificate
            {
                Id = id,
                UserId = "42",
                CertificateType = type,
                CertificateNumber = "CERT-" + id,
                TaxablePercent = taxablePercent,
                IssueDateUtc = issue,
                ExpirationDateUtc = expiration,
                TaxScheduleIds = scheduleIds.ToList()
            };
        }

        /// <summary>
        ///     A certificate applies from its issue day through its expiration day, comparing dates only; a future
        ///     or expired certificate does not apply.
        /// </summary>
        [TestMethod]
        public void Select_AppliesOnlyWithinTheCertificateDates()
        {
            var future = Certificate(1, TaxExemptionCertificateType.Resale, issue: new DateTime(2027, 3, 16));
            var expired = Certificate(2, TaxExemptionCertificateType.Resale, expiration: new DateTime(2027, 3, 14));
            Assert.IsNull(TaxExemptionResolver.Select(new[] { future, expired }, 5, SaleDate));

            var lastDay = Certificate(3, TaxExemptionCertificateType.Resale, issue: new DateTime(2027, 3, 15),
                expiration: new DateTime(2027, 3, 15));
            Assert.AreSame(lastDay, TaxExemptionResolver.Select(new[] { future, expired, lastDay }, 5, SaleDate));

            var open = Certificate(4, TaxExemptionCertificateType.OutOfStateUse);
            Assert.AreSame(open, TaxExemptionResolver.Select(new[] { open }, 5, SaleDate));
        }

        /// <summary>A certificate with no tax schedules covers every schedule; one with schedules covers only those.</summary>
        [TestMethod]
        public void Select_CoversOnlyTheListedTaxSchedules()
        {
            var scoped = Certificate(1, TaxExemptionCertificateType.DirectPayment, scheduleIds: new long[] { 7, 9 });

            Assert.AreSame(scoped, TaxExemptionResolver.Select(new[] { scoped }, 9, SaleDate));
            Assert.IsNull(TaxExemptionResolver.Select(new[] { scoped }, 5, SaleDate));

            var all = Certificate(2, TaxExemptionCertificateType.MultiplePointsOfUse, 40m);
            Assert.AreSame(all, TaxExemptionResolver.Select(new[] { scoped, all }, 5, SaleDate));
        }

        /// <summary>
        ///     A full exemption wins over a multiple points of use certificate, the lower taxable share wins between
        ///     MPU certificates, and the oldest certificate wins a tie; no certificates means none applies.
        /// </summary>
        [TestMethod]
        public void Select_PrefersFullExemptionThenLowestTaxableShare()
        {
            var mpu60 = Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse, 60m);
            var mpu25 = Certificate(2, TaxExemptionCertificateType.MultiplePointsOfUse, 25m);
            var resale = Certificate(3, TaxExemptionCertificateType.Resale);
            var resale2 = Certificate(4, TaxExemptionCertificateType.Resale);

            Assert.AreSame(mpu25, TaxExemptionResolver.Select(new[] { mpu60, mpu25 }, 5, SaleDate));
            Assert.AreSame(resale, TaxExemptionResolver.Select(new[] { mpu60, resale2, mpu25, resale }, 5, SaleDate));
            Assert.IsNull(TaxExemptionResolver.Select(new List<TaxExemptionCertificate>(), 5, SaleDate));
            Assert.IsNull(TaxExemptionResolver.Select(null, 5, SaleDate));
        }

        /// <summary>
        ///     Resale, out-of-state use and direct payment certificates leave nothing taxable; a multiple points of use
        ///     certificate leaves its taxable percent, kept within 0 to 100.
        /// </summary>
        [TestMethod]
        public void TaxableFraction_IsZeroForFullExemptionsAndThePercentForMpu()
        {
            Assert.AreEqual(0m, Certificate(1, TaxExemptionCertificateType.Resale, 50m).TaxableFraction);
            Assert.AreEqual(0m, Certificate(1, TaxExemptionCertificateType.OutOfStateUse).TaxableFraction);
            Assert.AreEqual(0m, Certificate(1, TaxExemptionCertificateType.DirectPayment).TaxableFraction);
            Assert.AreEqual(0.4m, Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse, 40m).TaxableFraction);
            Assert.AreEqual(1m, Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse, 150m).TaxableFraction);
            Assert.AreEqual(0m, Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse, -5m).TaxableFraction);

            // A line taxed at 9.5% with a 40% MPU share is taxed at 3.8%.
            Assert.AreEqual(0.038m,
                0.095m * Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse, 40m).TaxableFraction);
        }

        /// <summary>Validate reports each problem that would make a stored certificate unusable.</summary>
        [TestMethod]
        public void Validate_ReportsEachProblem()
        {
            Assert.AreEqual(0, Certificate(1, TaxExemptionCertificateType.Resale).Validate().Count);
            Assert.AreEqual(0, Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse, 0m).Validate().Count);

            var missing = new TaxExemptionCertificate { UserId = " ", CertificateNumber = "" };
            CollectionAssert.AreEquivalent(
                new[] { TaxExemptionCertificateProblem.MissingCustomer, TaxExemptionCertificateProblem.MissingNumber },
                missing.Validate());

            var tooLong = Certificate(1, TaxExemptionCertificateType.Resale);
            tooLong.CertificateNumber = new string('9', TaxExemptionCertificate.CertificateNumberMaxLength + 1);
            CollectionAssert.AreEqual(new[] { TaxExemptionCertificateProblem.NumberTooLong }, tooLong.Validate());

            CollectionAssert.AreEqual(new[] { TaxExemptionCertificateProblem.InvalidTaxablePercent },
                Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse).Validate());
            CollectionAssert.AreEqual(new[] { TaxExemptionCertificateProblem.InvalidTaxablePercent },
                Certificate(1, TaxExemptionCertificateType.MultiplePointsOfUse, 100.5m).Validate());

            CollectionAssert.AreEqual(new[] { TaxExemptionCertificateProblem.ExpiresBeforeIssue },
                Certificate(1, TaxExemptionCertificateType.Resale, issue: new DateTime(2027, 2, 1),
                    expiration: new DateTime(2027, 1, 31)).Validate());

            // A mistyped year must not reach the SQL datetime column (minimum 1753-01-01)
            CollectionAssert.AreEqual(new[] { TaxExemptionCertificateProblem.DateOutOfRange },
                Certificate(1, TaxExemptionCertificateType.Resale, expiration: new DateTime(202, 1, 1)).Validate());
            CollectionAssert.AreEqual(new[] { TaxExemptionCertificateProblem.DateOutOfRange },
                Certificate(1, TaxExemptionCertificateType.Resale, issue: new DateTime(1752, 12, 31)).Validate());

            var unknown = Certificate(1, (TaxExemptionCertificateType) 99);
            CollectionAssert.AreEqual(new[] { TaxExemptionCertificateProblem.UnknownType }, unknown.Validate());
        }

        /// <summary>Tax schedule ids are stored sorted and without duplicates, and junk in stored text is ignored.</summary>
        [TestMethod]
        public void ScheduleIds_RoundTripThroughStorageText()
        {
            Assert.AreEqual("3,7", TaxExemptionCertificate.FormatScheduleIds(new long[] { 7, 3, 3 }));
            Assert.AreEqual("", TaxExemptionCertificate.FormatScheduleIds(null));
            CollectionAssert.AreEqual(new long[] { 3, 7 }, TaxExemptionCertificate.ParseScheduleIds("3, 7,x,,3"));
            Assert.AreEqual(0, TaxExemptionCertificate.ParseScheduleIds(null).Count);
        }

        /// <summary>The applied certificate is recorded on the line and removed when a later calculation applies none.</summary>
        [TestMethod]
        public void RecordOnLine_SetsAndClearsTheAppliedCertificate()
        {
            var line = new LineItem();
            var certificate = Certificate(12, TaxExemptionCertificateType.OutOfStateUse);
            certificate.CertificateNumber = " DPO-2027-01 ";

            TaxExemptionResolver.RecordOnLine(line, certificate);
            Assert.AreEqual("12", line.CustomPropertyGet(Constants.HCC_KEY, TaxExemptionResolver.LineCertificateIdKey));
            Assert.AreEqual("DPO-2027-01", TaxExemptionResolver.RecordedCertificateNumber(line));

            TaxExemptionResolver.RecordOnLine(line, null);
            Assert.AreEqual("", TaxExemptionResolver.RecordedCertificateNumber(line));
            Assert.IsFalse(line.CustomProperties.Any(p => p.Key == TaxExemptionResolver.LineCertificateIdKey));

            TaxExemptionResolver.RecordOnLine(null, certificate);
        }
    }
}
