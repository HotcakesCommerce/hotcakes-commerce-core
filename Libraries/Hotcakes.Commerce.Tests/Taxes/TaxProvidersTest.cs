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

using System.Linq;
using Hotcakes.Commerce.Accounts;
using Hotcakes.Commerce.Taxes.Providers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hotcakes.Commerce.Tests.Taxes
{
    /// <summary>
    ///     Tests for tax provider lookup and per-store settings isolation in <see cref="TaxProviders" />.
    /// </summary>
    [TestClass]
    public class TaxProvidersTest
    {
        private const string LeakKey = "TaxProvidersTest.LeakKey";

        private static Store CreateStore(long id, string enabledProviderId)
        {
            var store = new Store {Id = id};
            store.Settings.TaxProviderEnabled = enabledProviderId;
            return store;
        }

        [TestMethod]
        public void CurrentTaxProvider_MatchesEnabledIdIgnoringCase()
        {
            var store = CreateStore(1, TaxProviders.AvataxServiceId.ToLowerInvariant());

            var provider = TaxProviders.CurrentTaxProvider(store);

            Assert.IsNotNull(provider);
            Assert.AreEqual(TaxProviders.AvataxServiceId, provider.ProviderId);
        }

        [TestMethod]
        public void CurrentTaxProvider_ReturnsNullWhenEnabledIdIsUnknown()
        {
            var store = CreateStore(1, "00000000-0000-0000-0000-000000000000");

            Assert.IsNull(TaxProviders.CurrentTaxProvider(store));
        }

        [TestMethod]
        public void CurrentTaxProvider_ReturnsNullWhenNoProviderIsEnabled()
        {
            var store = CreateStore(1, string.Empty);

            Assert.IsNull(TaxProviders.CurrentTaxProvider(store));
        }

        [TestMethod]
        public void Find_StillMatchesIdIgnoringCase()
        {
            var store = CreateStore(1, string.Empty);

            var provider = TaxProviders.Find(TaxProviders.AvataxServiceId.ToLowerInvariant(), store);

            Assert.IsNotNull(provider);
            Assert.AreEqual(TaxProviders.AvataxServiceId, provider.ProviderId);
        }

        [TestMethod]
        public void Find_ReturnsIsolatedSettingsForEachCall()
        {
            var storeA = CreateStore(1, TaxProviders.AvataxServiceId);
            var storeB = CreateStore(2, TaxProviders.AvataxServiceId);

            var providerA = TaxProviders.Find(TaxProviders.AvataxServiceId, storeA);
            providerA.Basesettings.AddOrUpdate(LeakKey, "store-a-secret");

            var providerB = TaxProviders.Find(TaxProviders.AvataxServiceId, storeB);

            Assert.AreNotSame(providerA, providerB);
            Assert.AreNotSame(providerA.Basesettings, providerB.Basesettings);
            Assert.IsFalse(providerB.Basesettings.ContainsKey(LeakKey));
        }

        [TestMethod]
        public void CurrentTaxProvider_ReturnsIsolatedSettingsForEachCall()
        {
            var storeA = CreateStore(1, TaxProviders.AvataxServiceId);
            var storeB = CreateStore(2, TaxProviders.AvataxServiceId);

            var providerA = TaxProviders.CurrentTaxProvider(storeA);
            providerA.Basesettings.AddOrUpdate(LeakKey, "store-a-secret");

            var providerB = TaxProviders.CurrentTaxProvider(storeB);

            Assert.AreNotSame(providerA, providerB);
            Assert.IsFalse(providerB.Basesettings.ContainsKey(LeakKey));
        }

        [TestMethod]
        public void AvailableProviders_DoesNotExposeTheRegistryList()
        {
            var list = TaxProviders.AvailableProviders();
            var originalCount = list.Count;
            list.Clear();

            Assert.AreEqual(originalCount, TaxProviders.AvailableProviders().Count);
            Assert.IsTrue(TaxProviders.AvailableProviders()
                .Any(p => p.ProviderId == TaxProviders.AvataxServiceId));
        }
    }
}
