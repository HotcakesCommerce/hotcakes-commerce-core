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
using System.Reflection;
using Hotcakes.Commerce.Accounts;

namespace Hotcakes.Commerce.Taxes.Providers
{
    /// <summary>
    /// Discovers, lists, and selects the tax provider instances available to the application.
    /// </summary>
    /// <remarks>
    /// Provider types are discovered once from the assemblies already loaded in the current
    /// <see cref="AppDomain"/>. Concrete <see cref="ITaxProvider"/> types are instantiated once as
    /// prototypes and ordered by <see cref="ITaxProvider.SortIndex"/>. Selecting a provider with
    /// <see cref="CurrentTaxProvider"/> or <see cref="Find"/> creates a new instance of the provider type
    /// (which therefore requires a public parameterless constructor) and loads only the requested store's
    /// settings into it.
    /// </remarks>
    public class TaxProviders
    {
        /// <summary>
        /// The fixed provider ID used by the Avalara tax provider.
        /// </summary>
        /// <remarks>
        /// The exact value is <c>A1C70FD1-DA71-42D1-A299-A0D3C4DAAF92</c>. It is persisted and referenced
        /// by existing installations and must not be changed, even though the containing type uses the
        /// historical spelling <c>Avatax</c>.
        /// </remarks>
        public const string AvataxServiceId = "A1C70FD1-DA71-42D1-A299-A0D3C4DAAF92";

        static TaxProviders()
        {
            if (Providers == null)
            {
                Providers = new List<ITaxProvider>();

                var type = typeof (ITaxProvider);
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                var methodTypes = new List<Type>();
                foreach (var assembly in assemblies)
                {
                    var assemblyTypes = GetLoadableTypes(assembly).Where(t => type.IsAssignableFrom(t) && !t.IsAbstract);
                    methodTypes.AddRange(assemblyTypes);
                }

                foreach (var methodType in methodTypes)
                {
                    Providers.Add((ITaxProvider) Activator.CreateInstance(methodType));
                }
                Providers = Providers.OrderBy(g => g.SortIndex).ToList();
            }
        }

        private static List<ITaxProvider> Providers { get; set; }

        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null);
            }
        }

        /// <summary>Gets all providers discovered during type initialization, ordered by sort index.</summary>
        /// <returns>A new list containing the discovered provider instances.</returns>
        /// <remarks>
        /// The list is a copy, so callers cannot add or remove registered providers. The instances in it
        /// are discovery prototypes with no store settings loaded; use them for identity and display only
        /// (<see cref="ITaxProvider.ProviderId"/>, <see cref="ITaxProvider.ProviderName"/>). To perform tax
        /// operations, use <see cref="CurrentTaxProvider"/> or <see cref="Find"/>, which return a
        /// store-configured instance.
        /// </remarks>
        public static List<ITaxProvider> AvailableProviders()
        {
            return new List<ITaxProvider>(Providers);
        }

        /// <summary>Gets the provider enabled in the specified store.</summary>
        /// <param name="store">The store whose <c>TaxProviderEnabled</c> setting identifies the provider.</param>
        /// <returns>
        /// A new provider instance configured with the store's settings, or <see langword="null"/> when no
        /// provider is enabled or the enabled ID does not match a discovered provider.
        /// </returns>
        /// <remarks>
        /// The enabled ID comparison is case-insensitive, matching <see cref="Find"/>. Each call returns a
        /// separate instance whose <see cref="ITaxProvider.Basesettings"/> contain only the specified
        /// store's settings, so settings never carry over between stores or requests.
        /// </remarks>
        public static ITaxProvider CurrentTaxProvider(Store store)
        {
            var taxProviderId = store.Settings.TaxProviderEnabled;
            if (string.IsNullOrEmpty(taxProviderId))
            {
                return null;
            }

            return CreateConfiguredProvider(FindPrototype(taxProviderId), store);
        }


        /// <summary>Finds a provider by ID and loads that provider's settings for the specified store.</summary>
        /// <param name="providerId">The provider ID to find; comparison is case-insensitive.</param>
        /// <param name="store">The store whose provider settings should be loaded.</param>
        /// <returns>
        /// A new provider instance configured with the store's settings, or <see langword="null"/> when no
        /// provider has the requested ID.
        /// </returns>
        /// <remarks>
        /// Each call returns a separate instance whose <see cref="ITaxProvider.Basesettings"/> contain only
        /// the specified store's settings, so settings never carry over between stores or requests.
        /// </remarks>
        public static ITaxProvider Find(string providerId, Store store)
        {
            return CreateConfiguredProvider(FindPrototype(providerId), store);
        }

        private static ITaxProvider FindPrototype(string providerId)
        {
            return Providers.FirstOrDefault(
                p => string.Equals(p.ProviderId, providerId, StringComparison.OrdinalIgnoreCase));
        }

        private static ITaxProvider CreateConfiguredProvider(ITaxProvider prototype, Store store)
        {
            if (prototype == null)
            {
                return null;
            }

            // A fresh instance per call keeps one store's settings (credentials, company code, debug mode)
            // from leaking into another store or a concurrent request through a shared Basesettings object.
            var provider = (ITaxProvider) Activator.CreateInstance(prototype.GetType());
            provider.Basesettings.Merge(store.Settings.TaxProviderSettingsGet(provider.ProviderId));
            return provider;
        }
    }
}
