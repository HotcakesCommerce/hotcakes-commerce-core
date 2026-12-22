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
using System.Web;
using System.Web.UI.WebControls;
using Hotcakes.Commerce.Orders;
using Hotcakes.Commerce.Taxes;
using Hotcakes.Common.Dnn;
using Hotcakes.Modules.Core.Admin.AppCode;

namespace Hotcakes.Modules.Core.Admin.Reports.Sales_Tax_Report
{
    /// <summary>
    /// Displays the administrative sales tax report.
    /// </summary>
    public partial class View : BaseReportPage
    {
        protected int TaxCount;

        #region Event Handlers

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            PageTitle = Localization.GetString("SalesTaxReport");
            PageMessageBox = ucMessageBox;
            btnDownloadReport.Click += btnDownloadReport_Click;
            btnDownloadJurisdictionReport.Click += btnDownloadJurisdictionReport_Click;

            if (!Page.IsPostBack)
            {
                LoadData();
            }
        }

        private void LoadData()
        {
            var orders = GetAllSelectedOrders();
            var reportData = new List<TaxReportLine>();

            foreach (var order in orders)
            {
                if (IsReportedOrder(order))
                {
                    var reportLine = reportData.
                        Where(rl => rl.CountryBvin == order.ShippingAddress.CountryBvin).
                        Where(rl => rl.RegionBvin == order.ShippingAddress.RegionBvin).
                        FirstOrDefault();

                    if (reportLine == null)
                    {
                        reportLine = new TaxReportLine
                        {
                            CountryBvin = order.ShippingAddress.CountryBvin,
                            RegionBvin = order.ShippingAddress.RegionBvin,
                            CountryName = order.ShippingAddress.CountryDisplayName,
                            RegionName = order.ShippingAddress.RegionDisplayName
                        };

                        reportData.Add(reportLine);
                    }

                    reportLine.TotalTax += order.TotalTax;
                }
            }

            TaxCount = reportData.Count;

            gvTaxReport.DataSource = reportData;
            gvTaxReport.DataBind();

            gvJurisdictionReport.DataSource = BuildJurisdictionReport(orders);
            gvJurisdictionReport.DataBind();

            ShowNoRecordsMessage(TaxCount == 0);
        }

        private void btnDownloadJurisdictionReport_Click(object sender, EventArgs e)
        {
            var rows = BuildJurisdictionReport(GetAllSelectedOrders());

            var response = HttpContext.Current.Response;
            CsvWriter.InitHttpResponse(response, "SalesTaxByJurisdiction.csv");

            using (var csv = new CsvWriter(response.OutputStream))
            {
                csv.WriteLine(Localization.GetString("TaxSchedule"), Localization.GetString("JurisdictionCode"),
                    Localization.GetString("TaxableSales"), Localization.GetString("NontaxableSales"),
                    Localization.GetString("TaxCollected"), Localization.GetString("LineCount"));

                foreach (var row in rows)
                {
                    csv.WriteLine(row.TaxScheduleName, row.JurisdictionCode,
                        row.TaxableSales.ToString("F2", CultureInfo.InvariantCulture),
                        row.NontaxableSales.ToString("F2", CultureInfo.InvariantCulture),
                        row.TaxCollected.ToString("F2", CultureInfo.InvariantCulture),
                        row.LineCount.ToString(CultureInfo.InvariantCulture));
                }
            }

            response.Flush();
            response.Close();
        }

        protected void gvJurisdictionReport_OnRowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.Header)
            {
                e.Row.Cells[0].Text = Localization.GetString("TaxSchedule");
                e.Row.Cells[1].Text = Localization.GetString("JurisdictionCode");
                e.Row.Cells[2].Text = Localization.GetString("TaxableSales");
                e.Row.Cells[3].Text = Localization.GetString("NontaxableSales");
                e.Row.Cells[4].Text = Localization.GetString("TaxCollected");
            }
            else if (e.Row.RowType == DataControlRowType.DataRow)
            {
                var row = (TaxJurisdictionReportLine) e.Row.DataItem;
                if (string.IsNullOrEmpty(row.TaxScheduleName))
                    e.Row.Cells[0].Text = HttpUtility.HtmlEncode(Localization.GetString("NoTaxSchedule"));
                if (string.IsNullOrEmpty(row.JurisdictionCode))
                    e.Row.Cells[1].Text = HttpUtility.HtmlEncode(Localization.GetString("NoJurisdiction"));
            }
        }

        private void btnDownloadReport_Click(object sender, EventArgs e)
        {
            var orders = GetAllSelectedOrders();

            var response = HttpContext.Current.Response;

            var filename = "SalesTaxReport.csv";
            CsvWriter.InitHttpResponse(response, filename);

            using (var csv = new CsvWriter(response.OutputStream))
            {
                csv.WriteLine(Localization.GetString("OrderNumber"), Localization.GetString("OrderDate"),
                    Localization.GetString("OrderTotal"), Localization.GetString("TaxTotal"),
                    Localization.GetString("CountryName"), Localization.GetString("RegionName"),
                    Localization.GetString("PostalCode"));

                foreach (var order in orders)
                {
                    if (IsReportedOrder(order))
                    {
                        csv.WriteLine(order.OrderNumber, order.TimeOfOrderUtc.ToString(), order.TotalGrand.ToString("C"),
                            order.TotalTax.ToString("C"), order.ShippingAddress.CountryDisplayName,
                            order.ShippingAddress.RegionDisplayName, order.ShippingAddress.PostalCode);
                    }
                }
            }

            response.Flush();
            response.Close();
        }

        protected void gvTaxReport_OnRowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.Header)
            {
                e.Row.Cells[0].Text = Localization.GetString("Country");
                e.Row.Cells[1].Text = Localization.GetString("Region");
                e.Row.Cells[2].Text = Localization.GetString("TotalTax");
            }
        }

        #endregion

        #region Implementation

        private void ShowNoRecordsMessage(bool show)
        {
            pnlReportData.Visible = !show;
            lblNoTransactionsMessage.Visible = show;
        }

        protected override void BindReport()
        {
            LoadData();
        }

        private List<OrderSnapshot> GetAllSelectedOrders()
        {
            var creteria = new OrderSearchCriteria
            {
                StartDateUtc = ucDateRangePicker.GetStartDateUtc(HccApp),
                EndDateUtc = ucDateRangePicker.GetEndDateUtc(HccApp)
            };

            var orders = HccApp.OrderServices.Orders.FindByCriteria(creteria);

            return orders;
        }

        private static bool IsReportedOrder(OrderSnapshot order)
        {
            return order.StatusCode == OrderStatusCode.Completed ||
                   order.StatusCode == OrderStatusCode.ReadyForShipping;
        }

        private List<TaxJurisdictionReportLine> BuildJurisdictionReport(List<OrderSnapshot> orders)
        {
            var reported = orders.Where(IsReportedOrder).ToList();
            if (reported.Count == 0) return new List<TaxJurisdictionReportLine>();

            var itemsByOrder = HccApp.OrderServices.Orders.FindLineItemsForOrders(reported)
                .GroupBy(i => i.OrderBvin, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);
            var scheduleNames = HccApp.OrderServices.TaxSchedules.FindAll(HccApp.CurrentStore.Id)
                .GroupBy(s => s.Id)
                .ToDictionary(g => g.Key, g => g.First().Name);

            var reportOrders = reported.Select(o => new TaxReportOrder
            {
                TotalOrderDiscounts = o.TotalOrderDiscounts,
                IsRecurring = o.IsRecurring,
                Items = itemsByOrder.ContainsKey(o.bvin) ? itemsByOrder[o.bvin] : new List<LineItem>()
            });

            return TaxJurisdictionReport.Build(reportOrders, HccApp.CurrentStore.Settings.ApplyVATRules,
                id => scheduleNames.ContainsKey(id) ? scheduleNames[id] : null);
        }

        #endregion
    }
}
