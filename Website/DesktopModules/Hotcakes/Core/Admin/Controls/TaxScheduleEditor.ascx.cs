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
using System.Web;
using System.Web.UI.WebControls;
using Hotcakes.Commerce;
using Hotcakes.Commerce.Globalization;
using Hotcakes.Commerce.Taxes;
using Hotcakes.Modules.Core.Admin.AppCode;

namespace Hotcakes.Modules.Core.Admin.Controls
{
    public partial class TaxScheduleEditor : HccUserControl
    {
        public long? TaxScheduleId
        {
            get
            {
                if (ViewState["TaxScheduleId"] == null)
                    return null;
                return Convert.ToInt64(ViewState["TaxScheduleId"]);
            }
            set { ViewState["TaxScheduleId"] = value; }
        }

        /// <summary>Gets or sets the id of the rate being edited in the entry row, or null when adding.</summary>
        private long? EditingTaxId
        {
            get
            {
                if (ViewState["EditingTaxId"] == null)
                    return null;
                return Convert.ToInt64(ViewState["EditingTaxId"]);
            }
            set { ViewState["EditingTaxId"] = value; }
        }

        public bool Save()
        {
            var result = false;

            if (Page.IsValid)
            {
                TaxSchedule ts;
                if (TaxScheduleId.HasValue)
                {
                    ts = HccApp.OrderServices.TaxSchedules.FindForThisStore(TaxScheduleId.Value);
                    ts.Name = txtScheduleName.Text.Trim();
                }
                else
                {
                    ts = new TaxSchedule();
                    ts.Name = txtScheduleName.Text.Trim();
                    HccApp.OrderServices.TaxSchedules.Create(ts);

                    TaxScheduleId = ts.TaxScheduleId();
                }

                decimal defaultRate = 0;
                if (decimal.TryParse(txtDefaultRate.Text.Trim(), out defaultRate))
                {
                    ts.DefaultRate = defaultRate;
                }

                decimal defaultShippingRate = 0;
                if (decimal.TryParse(txtDefaultShippingRate.Text.Trim(), out defaultShippingRate))
                {
                    ts.DefaultShippingRate = defaultShippingRate;
                }

                result = HccApp.OrderServices.TaxSchedules.Update(ts);

                if (!result)
                {
                    ucMessageBox.ShowError("Failed to update tax schedule");
                }
            }

            return result;
        }

        public void LoadSchedule()
        {
            ExitEditMode();
            ClearImport();

            if (TaxScheduleId.HasValue)
            {
                var ts = HccApp.OrderServices.TaxSchedules.FindForThisStore(TaxScheduleId.Value);
                txtScheduleName.Text = ts.Name;
                txtDefaultRate.Text = ts.DefaultRate.ToString("#.000");
                txtDefaultShippingRate.Text = ts.DefaultShippingRate.ToString("#.000");
                LoadRates(TaxScheduleId.Value);
            }
        }

        protected void btnDelete_OnPreRender(object sender, EventArgs e)
        {
            var link = (LinkButton) sender;
            link.Text = Localization.GetString("Delete");
        }

        protected void btnHdnClick_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(hdnTaxScheduleId.Value))
            {
                TaxScheduleId = null;
                ExitEditMode();
                ClearImport();
                ClearControls();
            }
            else
            {
                TaxScheduleId = Convert.ToInt64(hdnTaxScheduleId.Value);
                LoadSchedule();
            }
        }

        #region Event Handlers

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (!Page.IsPostBack)
            {
                TaxScheduleId = null;

                LocalizeView();

                rblImportMode.Items.Add(new ListItem(Localization.GetString("ImportModeAppend"), "append"));
                rblImportMode.Items.Add(new ListItem(Localization.GetString("ImportModeReplace"), "replace"));
                rblImportMode.SelectedValue = "append";

                PopulateCountries();

                var homeCountry = HccApp.GlobalizationServices.Countries.Find(WebAppSettings.ApplicationCountryBvin);

                ddlCountries.SelectedValue = homeCountry.IsoAlpha3;

                if (!string.IsNullOrEmpty(ddlCountries.SelectedValue))
                {
                    PopulateRegions(ddlCountries.SelectedValue);
                }

                LoadSchedule();
            }
        }

        protected void rptRates_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType == ListItemType.Item || e.Item.ItemType == ListItemType.AlternatingItem)
            {
                var litCountryName = e.Item.FindControl("litCountryName") as Literal;
                var litRegionName = e.Item.FindControl("litRegionName") as Literal;
                var litPostalCode = e.Item.FindControl("litPostalCode") as Literal;
                var litCity = e.Item.FindControl("litCity") as Literal;
                var litJurisdictionCode = e.Item.FindControl("litJurisdictionCode") as Literal;
                var litRate = e.Item.FindControl("litRate") as Literal;
                var litShippingRate = e.Item.FindControl("litShippingRate") as Literal;
                var litApplyToShipping = e.Item.FindControl("litApplyToShipping") as Literal;
                var btnDelete = e.Item.FindControl("btnDelete") as LinkButton;

                var tax = e.Item.DataItem as Tax;
                var country = HccApp.GlobalizationServices.Countries.FindByISOCode(tax.CountryIsoAlpha3);
                var region = country != null ? country.FindRegion(tax.RegionAbbreviation) : null;

                litCountryName.Text = country != null ? country.DisplayName : tax.CountryIsoAlpha3;
                litRegionName.Text = region != null ? region.DisplayName : tax.RegionAbbreviation;
                litPostalCode.Text = System.Web.HttpUtility.HtmlEncode(tax.PostalCode);
                litCity.Text = System.Web.HttpUtility.HtmlEncode(tax.City);
                litJurisdictionCode.Text = System.Web.HttpUtility.HtmlEncode(tax.JurisdictionCode);
                litRate.Text = tax.Rate.ToString("#.000");
                litShippingRate.Text = tax.ShippingRate.ToString("#.000");
                litApplyToShipping.Text = tax.ApplyToShipping ? "Yes" : "No";

                btnDelete.CommandArgument = tax.Id.ToString();

                var btnEdit = e.Item.FindControl("btnEdit") as LinkButton;
                btnEdit.CommandArgument = tax.Id.ToString();
            }
        }

        protected void btnEdit_OnPreRender(object sender, EventArgs e)
        {
            var link = (LinkButton) sender;
            link.Text = Localization.GetString("Edit");
        }

        protected void btnEdit_Command(object sender, CommandEventArgs e)
        {
            var tax = FindRateInSchedule(long.Parse(e.CommandArgument.ToString()));
            if (tax == null)
            {
                ucMessageBox.ShowError(Localization.GetString("RateNotFound"));
                return;
            }

            // The entry row can only hold a country and region from its lists. A rate outside them (for example
            // in a disabled country, or created through the API) is not edited here, so saving cannot move it.
            if (ddlCountries.Items.FindByValue(tax.CountryIsoAlpha3 ?? string.Empty) == null)
            {
                ucMessageBox.ShowError(Localization.GetString("RateNotEditable"));
                return;
            }

            var previousCountry = ddlCountries.SelectedValue;
            var previousRegion = ddlRegions.SelectedValue;
            ddlCountries.SelectedValue = tax.CountryIsoAlpha3;
            PopulateRegions(tax.CountryIsoAlpha3);
            var region = ddlRegions.Items.FindByValue(tax.RegionAbbreviation ?? string.Empty);
            if (region == null)
            {
                ddlCountries.SelectedValue = previousCountry;
                PopulateRegions(previousCountry);
                ddlRegions.ClearSelection();
                var restored = ddlRegions.Items.FindByValue(previousRegion);
                if (restored != null) restored.Selected = true;
                ucMessageBox.ShowError(Localization.GetString("RateNotEditable"));
                return;
            }
            ddlRegions.ClearSelection();
            region.Selected = true;

            txtPostalCode.Text = tax.PostalCode;
            txtCity.Text = tax.City;
            txtJurisdictionCode.Text = tax.JurisdictionCode;
            txtRate.Text = tax.Rate.ToString("0.##########", CultureInfo.CurrentCulture);
            txtShippingRate.Text = tax.ShippingRate.ToString("0.##########", CultureInfo.CurrentCulture);
            chkApplyToShipping.Checked = tax.ApplyToShipping;

            EditingTaxId = tax.Id;
            btnNew.Text = Localization.GetString("btnSaveRate");
            btnCancelEdit.Visible = true;
        }

        protected void btnCancelEdit_Click(object sender, EventArgs e)
        {
            ExitEditMode();
            if (TaxScheduleId.HasValue) LoadRates(TaxScheduleId.Value);
        }

        protected void btnExport_Click(object sender, EventArgs e)
        {
            if (!TaxScheduleId.HasValue ||
                HccApp.OrderServices.TaxSchedules.FindForThisStore(TaxScheduleId.Value) == null)
            {
                ucMessageBox.ShowError(Localization.GetString("SaveScheduleFirst"));
                return;
            }

            var rates = HccApp.OrderServices.Taxes.FindByTaxSchedule(HccApp.CurrentStore.Id, TaxScheduleId.Value);
            var csv = TaxRateCsv.Export(rates);
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();

            var response = HttpContext.Current.Response;
            response.Clear();
            response.ContentType = "text/csv";
            response.AddHeader("Content-Disposition",
                "attachment; filename=tax-rates-" + TaxScheduleId.Value.ToString(CultureInfo.InvariantCulture) +
                ".csv");
            response.BinaryWrite(bytes);
            response.Flush();
            response.Close();
        }

        protected void btnPreviewImport_Click(object sender, EventArgs e)
        {
            var result = ParseImport();
            ShowImportResult(result);
        }

        protected void btnImport_Click(object sender, EventArgs e)
        {
            var result = ParseImport();
            if (!result.IsValid)
            {
                ShowImportResult(result);
                return;
            }

            if (!TaxScheduleId.HasValue)
            {
                // The Import button skips validation, so validate the schedule fields before Save reads IsValid.
                Page.Validate(string.Empty);
                if (string.IsNullOrWhiteSpace(txtScheduleName.Text) || !Save() || !TaxScheduleId.HasValue)
                {
                    ucMessageBox.ShowError(Localization.GetString("SaveScheduleFirst"));
                    return;
                }
            }

            if (HccApp.OrderServices.TaxSchedules.FindForThisStore(TaxScheduleId.Value) == null)
            {
                ucMessageBox.ShowError(Localization.GetString("SaveScheduleFirst"));
                return;
            }

            var replace = rblImportMode.SelectedValue == "replace";
            var summary = HccApp.OrderServices.Taxes.ImportRates(TaxScheduleId.Value, result.Rates, replace);

            ExitEditMode();
            ClearImport();
            LoadRates(TaxScheduleId.Value);

            var message = string.Format(Localization.GetString("ImportComplete"), summary.Created, summary.Skipped,
                summary.Deleted, summary.Failed);
            if (summary.Failed > 0)
                ucMessageBox.ShowWarning(message);
            else
                ucMessageBox.ShowOk(message);
        }

        protected void ddlCountries_SelectedIndexChanged(object Sender, EventArgs E)
        {
            PopulateRegions(ddlCountries.SelectedValue);
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            if (Page.IsValid)
            {
                if (EditingTaxId.HasValue)
                {
                    var existing = FindRateInSchedule(EditingTaxId.Value);
                    if (existing == null)
                    {
                        ucMessageBox.ShowError(Localization.GetString("RateNotFound"));
                        ExitEditMode();
                        if (TaxScheduleId.HasValue) LoadRates(TaxScheduleId.Value);
                        return;
                    }

                    existing.CountryIsoAlpha3 = ddlCountries.SelectedValue;
                    existing.RegionAbbreviation = ddlRegions.SelectedValue;
                    existing.ApplyToShipping = chkApplyToShipping.Checked;
                    existing.PostalCode = txtPostalCode.Text.Trim();
                    existing.City = txtCity.Text.Trim();
                    existing.JurisdictionCode = txtJurisdictionCode.Text.Trim();
                    existing.Rate = decimal.Parse(txtRate.Text.Trim());
                    existing.ShippingRate = decimal.Parse(txtShippingRate.Text.Trim());
                    existing.StoreId = HccApp.CurrentStore.Id;

                    if (!HccApp.OrderServices.Taxes.Update(existing))
                    {
                        ucMessageBox.ShowError(Localization.GetString("RateUpdateFailed"));
                    }

                    ExitEditMode();
                    LoadRates(TaxScheduleId.Value);
                    return;
                }

                if (!TaxScheduleId.HasValue)
                {
                    Save();
                }

                var t = new Tax();
                t.CountryIsoAlpha3 = ddlCountries.SelectedValue;
                t.ApplyToShipping = chkApplyToShipping.Checked;
                t.PostalCode = txtPostalCode.Text.Trim();
                t.City = txtCity.Text.Trim();
                t.JurisdictionCode = txtJurisdictionCode.Text.Trim();
                t.Rate = decimal.Parse(txtRate.Text.Trim());
                t.ShippingRate = decimal.Parse(txtShippingRate.Text.Trim());
                t.RegionAbbreviation = ddlRegions.SelectedValue;
                t.StoreId = HccApp.CurrentStore.Id;
                t.TaxScheduleId = TaxScheduleId.Value;

                HccApp.OrderServices.Taxes.Create(t);
                LoadRates(TaxScheduleId.Value);
            }
        }

        protected void btnDelete_Command(object sender, CommandEventArgs e)
        {
            var taxId = long.Parse(e.CommandArgument.ToString());
            HccApp.OrderServices.Taxes.Delete(taxId);

            if (EditingTaxId == taxId) ExitEditMode();
            LoadRates(TaxScheduleId.Value);
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);

            divDefaultRate.Visible = HccApp.CurrentStore.Settings.ApplyVATRules;
            divDefaultShippingRate.Visible = HccApp.CurrentStore.Settings.ApplyVATRules;
        }

        #endregion

        #region Implementation

        private void ClearControls()
        {
            txtScheduleName.Text = string.Empty;
            txtDefaultRate.Text = string.Empty;
            txtDefaultShippingRate.Text = string.Empty;

            txtPostalCode.Text = string.Empty;
            txtCity.Text = string.Empty;
            txtJurisdictionCode.Text = string.Empty;
            txtRate.Text = string.Empty;
            txtShippingRate.Text = string.Empty;

            rptRates.DataSource = null;
            rptRates.DataBind();
        }

        private void PopulateCountries()
        {
            ddlCountries.DataSource = HccApp.GlobalizationServices.Countries.FindActiveCountries();
            ddlCountries.DataValueField = "IsoAlpha3";
            ddlCountries.DataTextField = "DisplayName";
            ddlCountries.DataBind();
        }

        private void PopulateRegions(string isoAlpha3)
        {
            ddlRegions.Items.Clear();
            var country = HccApp.GlobalizationServices.Countries.FindByISOCode(isoAlpha3);
            var regions = country != null ? country.Regions : null;
            ddlRegions.DataSource = regions;
            ddlRegions.DataTextField = "DisplayName";
            ddlRegions.DataValueField = "Abbreviation";
            ddlRegions.DataBind();

            var li = new ListItem("- All States/Regions -", string.Empty);
            ddlRegions.Items.Insert(0, li);
        }

        private void LoadRates(long taxScheduleId)
        {
            var taxRates = HccApp.OrderServices.Taxes.FindByTaxSchedule(HccApp.CurrentStore.Id, taxScheduleId);

            rptRates.DataSource = taxRates;
            rptRates.DataBind();

            txtPostalCode.Text = string.Empty;
            txtCity.Text = string.Empty;
            txtJurisdictionCode.Text = string.Empty;
            txtRate.Text = string.Empty;
            txtShippingRate.Text = string.Empty;
        }

        /// <summary>Finds a rate by id in the current store, only when it belongs to the schedule being edited.</summary>
        private Tax FindRateInSchedule(long taxId)
        {
            if (!TaxScheduleId.HasValue) return null;
            var tax = HccApp.OrderServices.Taxes.Find(taxId);
            return tax != null && tax.TaxScheduleId == TaxScheduleId.Value ? tax : null;
        }

        private void ExitEditMode()
        {
            EditingTaxId = null;
            btnNew.Text = Localization.GetString("btnNew");
            btnCancelEdit.Visible = false;
        }

        private void ClearImport()
        {
            txtImport.Text = string.Empty;
            litImportSummary.Text = string.Empty;
            blImportErrors.Items.Clear();
            btnImport.Enabled = false;
        }

        private TaxRateCsvParseResult ParseImport()
        {
            var countries = new Dictionary<string, Country>(StringComparer.OrdinalIgnoreCase);

            return TaxRateCsv.Parse(txtImport.Text, ddlCountries.SelectedValue, ddlRegions.SelectedValue,
                (countryCode, regionCode) =>
                {
                    Country country;
                    if (!countries.TryGetValue(countryCode, out country))
                    {
                        country = HccApp.GlobalizationServices.Countries.FindByISOCode(countryCode);
                        countries[countryCode] = country;
                    }

                    // Rates match orders by the three-letter code and the exact region abbreviation, and the entry
                    // row lists only the store's countries, so anything else is refused rather than stored as typed.
                    if (country == null || ddlCountries.Items.FindByValue(country.IsoAlpha3) == null)
                        return string.Format(Localization.GetString("UnknownCountry"), countryCode);

                    if (!string.Equals(country.IsoAlpha3, countryCode, StringComparison.Ordinal))
                        return string.Format(Localization.GetString("UseAlpha3Country"), countryCode,
                            country.IsoAlpha3);

                    if (!string.IsNullOrEmpty(regionCode) && (country.Regions == null || !country.Regions.Any(r =>
                            string.Equals(r.Abbreviation, regionCode, StringComparison.Ordinal))))
                        return string.Format(Localization.GetString("UnknownRegion"), regionCode, countryCode);

                    return null;
                });
        }

        private void ShowImportResult(TaxRateCsvParseResult result)
        {
            const int maxErrorsShown = 50;

            blImportErrors.Items.Clear();
            foreach (var error in result.Errors.Take(maxErrorsShown))
            {
                blImportErrors.Items.Add(string.Format(Localization.GetString("ImportLineError"), error.LineNumber, error.Message));
            }
            if (result.Errors.Count > maxErrorsShown)
            {
                blImportErrors.Items.Add(string.Format(Localization.GetString("ImportMoreErrors"), result.Errors.Count - maxErrorsShown));
            }

            litImportSummary.Text = HttpUtility.HtmlEncode(result.IsValid
                ? string.Format(Localization.GetString("ImportReady"), result.Rates.Count)
                : string.Format(Localization.GetString("ImportHasErrors"), result.Errors.Count));
            btnImport.Enabled = result.IsValid;
        }

        private void LocalizeView()
        {
            rfvRate.ErrorMessage = Localization.GetString("rfvRate.ErrorMessage");
            cvRate.ErrorMessage = Localization.GetString("cvRate.ErrorMessage");
            rfvShippingRate.ErrorMessage = Localization.GetString("rfvShippingRate.ErrorMessage");
            cvShippingRate.ErrorMessage = Localization.GetString("cvShippingRate.ErrorMessage");
            rvDefaultRate.ErrorMessage = Localization.GetString("rvDefaultRate.ErrorMessage");
            rvDefaultShippingRate.ErrorMessage = Localization.GetString("rvDefaultShippingRate.ErrorMessage");
            rfvScheduleName.ErrorMessage = Localization.GetString("rfvScheduleName.ErrorMessage");
            rfvScheduleNameWithGroup.ErrorMessage = Localization.GetString("rfvScheduleNameWithGroup.ErrorMessage");
        }

        #endregion
    }
}
