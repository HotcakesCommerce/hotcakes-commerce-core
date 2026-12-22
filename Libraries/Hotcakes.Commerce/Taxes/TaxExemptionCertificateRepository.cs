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
using Hotcakes.Commerce.Data;
using Hotcakes.Commerce.Data.EF;

namespace Hotcakes.Commerce.Taxes
{
    /// <summary>Persists customer tax exemption certificates, always within the current store.</summary>
    public class TaxExemptionCertificateRepository :
        HccSimpleRepoBase<hcc_TaxExemptionCertificate, TaxExemptionCertificate>
    {
        /// <summary>Initializes the repository with the supplied commerce request context.</summary>
        /// <param name="context">The request context whose current store scopes every operation.</param>
        public TaxExemptionCertificateRepository(HccRequestContext context)
            : base(context)
        {
        }

        /// <summary>Maps a database row to the model.</summary>
        /// <param name="data">The database row.</param>
        /// <param name="model">The model receiving the values.</param>
        protected override void CopyDataToModel(hcc_TaxExemptionCertificate data, TaxExemptionCertificate model)
        {
            model.Id = data.Id;
            model.StoreId = data.StoreId;
            model.UserId = data.UserId ?? string.Empty;
            model.CertificateType = (TaxExemptionCertificateType) data.CertificateType;
            model.CertificateNumber = data.CertificateNumber ?? string.Empty;
            model.IssueDateUtc = data.IssueDateUtc;
            model.ExpirationDateUtc = data.ExpirationDateUtc;
            model.TaxScheduleIds = TaxExemptionCertificate.ParseScheduleIds(data.TaxScheduleIds);
            model.TaxablePercent = data.TaxablePercent;
            model.LastUpdatedUtc = data.LastUpdatedUtc;
        }

        /// <summary>Maps the model to a database row.</summary>
        /// <param name="data">The database row receiving the values.</param>
        /// <param name="model">The model to persist.</param>
        protected override void CopyModelToData(hcc_TaxExemptionCertificate data, TaxExemptionCertificate model)
        {
            data.Id = model.Id;
            data.StoreId = model.StoreId;
            data.UserId = (model.UserId ?? string.Empty).Trim();
            data.CertificateType = (int) model.CertificateType;
            data.CertificateNumber = (model.CertificateNumber ?? string.Empty).Trim();
            data.IssueDateUtc = model.IssueDateUtc.HasValue ? model.IssueDateUtc.Value.Date : (DateTime?) null;
            data.ExpirationDateUtc =
                model.ExpirationDateUtc.HasValue ? model.ExpirationDateUtc.Value.Date : (DateTime?) null;
            data.TaxScheduleIds = TaxExemptionCertificate.FormatScheduleIds(model.TaxScheduleIds);
            data.TaxablePercent = model.CertificateType == TaxExemptionCertificateType.MultiplePointsOfUse
                ? model.TaxablePercent
                : null;
            data.LastUpdatedUtc = model.LastUpdatedUtc;
        }

        /// <summary>Creates a certificate in the current store.</summary>
        /// <param name="item">The certificate. Its store is set to the current store.</param>
        /// <returns><see langword="false" /> when <see cref="TaxExemptionCertificate.Validate" /> finds a problem or the save fails.</returns>
        public override bool Create(TaxExemptionCertificate item)
        {
            if (item == null || item.Validate().Count > 0) return false;

            item.StoreId = Context.CurrentStore.Id;
            item.LastUpdatedUtc = DateTime.UtcNow;
            return base.Create(item);
        }

        /// <summary>Updates a certificate of the current store.</summary>
        /// <param name="item">The certificate, identified by its id.</param>
        /// <returns><see langword="false" /> when it is invalid, belongs to another store, or the save fails.</returns>
        public bool Update(TaxExemptionCertificate item)
        {
            if (item == null || item.Validate().Count > 0) return false;

            var storeId = Context.CurrentStore.Id;
            var id = item.Id;
            item.StoreId = storeId;
            item.LastUpdatedUtc = DateTime.UtcNow;
            return Update(item, y => y.Id == id && y.StoreId == storeId);
        }

        /// <summary>Deletes a certificate of the current store.</summary>
        /// <param name="id">The certificate id.</param>
        /// <returns><see langword="true" /> when a certificate of the current store was deleted.</returns>
        public bool Delete(long id)
        {
            var storeId = Context.CurrentStore.Id;
            return Delete(y => y.Id == id && y.StoreId == storeId);
        }

        /// <summary>Finds a certificate of the current store.</summary>
        /// <param name="id">The certificate id.</param>
        /// <returns>The certificate, or <see langword="null" /> when it is not in the current store.</returns>
        public TaxExemptionCertificate Find(long id)
        {
            var storeId = Context.CurrentStore.Id;
            return FindFirstPoco(y => y.Id == id && y.StoreId == storeId);
        }

        /// <summary>Gets a customer's certificates in the current store, oldest first.</summary>
        /// <param name="userId">The customer account identifier.</param>
        /// <returns>The certificates; empty when the identifier is empty.</returns>
        public List<TaxExemptionCertificate> FindForCustomer(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return new List<TaxExemptionCertificate>();

            var storeId = Context.CurrentStore.Id;
            var id = userId.Trim();
            return FindListPoco(q => q.Where(y => y.StoreId == storeId && y.UserId == id).OrderBy(y => y.Id));
        }

        /// <summary>Deletes a customer's certificates in the current store, for example when the customer is deleted.</summary>
        /// <param name="userId">The customer account identifier.</param>
        public void DeleteForCustomer(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;

            var storeId = Context.CurrentStore.Id;
            var id = userId.Trim();
            Delete(y => y.StoreId == storeId && y.UserId == id);
        }

        /// <summary>Deletes every certificate of a store.</summary>
        /// <param name="storeId">The store being destroyed.</param>
        internal void DestroyAllForStore(long storeId)
        {
            Delete(y => y.StoreId == storeId);
        }
    }
}
