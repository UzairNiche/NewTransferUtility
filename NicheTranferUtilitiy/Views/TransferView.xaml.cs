using Microsoft.Extensions.Configuration;
using NicheMuhanCoporateApi;
using NicheShopifyIntegratorV1;
using NicheTranferUtility.Models;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace NicheTranferUtility.Views
{
    public partial class TransferView : UserControl
    {
        private readonly ProductRepository _productRepo;
        private readonly FileLoggerServ _logger;

        public TransferView()
        {
            InitializeComponent();

            rbDefaultSeason.Checked   += RbDefaultSeason_Checked;
            rbDefaultSeason.Unchecked += RbDefaultSeason_Unchecked;
            rbOtherOptions.Checked    += RbOtherOptions_Checked;
            rbOtherOptions.Unchecked  += RbOtherOptions_Unchecked;

            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            IConfiguration cfg = builder.Build();
            IDapperHelper dapper = new DapperHelper(cfg);
            _productRepo = new ProductRepository(dapper);
            _logger      = new FileLoggerServ(cfg);

            Loaded += TransferView_Loaded;
        }

        private async void TransferView_Loaded(object sender, RoutedEventArgs e)
        {
            // Sync initial disabled state for order dropdowns (bulk is default)
            pnlChooseSO.IsEnabled      = rbOrderSingle.IsChecked == true;
            pnlChooseInvoice.IsEnabled = rbOrderSingle.IsChecked == true;

            await LoadSeasonsAsync();
            await LoadPricePointsAsync();
            await LoadSalesOrdersAsync();
            await LoadInvoicesAsync();
            await LoadRecevingLocationRMS();
            await LoadIssueLocationRMS();
            await UpdateCountsAsync();
        }

        // ─── Season card ──────────────────────────────────────────────────────

        private void RbDefaultSeason_Checked(object sender, RoutedEventArgs e)   => DisableAllSeasonOptions();
        private void RbDefaultSeason_Unchecked(object sender, RoutedEventArgs e) { }
        private void RbOtherOptions_Checked(object sender, RoutedEventArgs e)    => EnableAllSeasonOptions();
        private void RbOtherOptions_Unchecked(object sender, RoutedEventArgs e)  => DisableAllSeasonOptions();

        private void EnableAllSeasonOptions()
        {
            chkDepartment.IsEnabled     = true;
            chkCategory.IsEnabled       = true;
            chkRange.IsEnabled          = true;
            chkStory.IsEnabled          = true;
            chkExistingSeason.IsEnabled = true;
            chkUserDefined.IsEnabled    = true;
            cmbExistingSeason.IsEnabled    = chkExistingSeason.IsChecked == true;
            txtUserDefinedSeason.IsEnabled = chkUserDefined.IsChecked    == true;
        }

        private void DisableAllSeasonOptions()
        {
            chkDepartment.IsEnabled     = false;
            chkCategory.IsEnabled       = false;
            chkRange.IsEnabled          = false;
            chkStory.IsEnabled          = false;
            chkExistingSeason.IsEnabled = false;
            chkUserDefined.IsEnabled    = false;
            cmbExistingSeason.IsEnabled    = false;
            txtUserDefinedSeason.IsEnabled = false;
            UncheckAllSeasonOptions();
        }

        private void UncheckAllSeasonOptions()
        {
            chkDepartment.IsChecked     = false;
            chkCategory.IsChecked       = false;
            chkRange.IsChecked          = false;
            chkStory.IsChecked          = false;
            chkExistingSeason.IsChecked = false;
            chkUserDefined.IsChecked    = false;
        }

        private async void SeasonOption_Checked(object sender, RoutedEventArgs e)
        {
            var cb = sender as CheckBox;
            if (cb == null) return;

            chkDepartment.IsChecked     = (cb == chkDepartment);
            chkCategory.IsChecked       = (cb == chkCategory);
            chkRange.IsChecked          = (cb == chkRange);
            chkStory.IsChecked          = (cb == chkStory);
            chkExistingSeason.IsChecked = (cb == chkExistingSeason);
            chkUserDefined.IsChecked    = (cb == chkUserDefined);

            cmbExistingSeason.IsEnabled    = (cb == chkExistingSeason);
            txtUserDefinedSeason.IsEnabled = (cb == chkUserDefined);

            if (cb == chkExistingSeason)
                await LoadSeasonsAsync();
        }

        private void SeasonOption_Unchecked(object sender, RoutedEventArgs e)
        {
            var cb = sender as CheckBox;
            if (cb == chkExistingSeason)   cmbExistingSeason.IsEnabled    = false;
            else if (cb == chkUserDefined) txtUserDefinedSeason.IsEnabled = false;
        }

        // ─── Transfer mode toggles ────────────────────────────────────────────

        private void RbOrderMode_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlOrderBulk == null) return;
            bool isSingle = rbOrderSingle.IsChecked == true;
            pnlOrderBulk.Visibility   = isSingle ? Visibility.Collapsed : Visibility.Visible;
            pnlOrderSingle.Visibility = isSingle ? Visibility.Visible   : Visibility.Collapsed;

            if (pnlChooseSO != null)      pnlChooseSO.IsEnabled      = isSingle;
            if (pnlChooseInvoice != null) pnlChooseInvoice.IsEnabled = isSingle;
        }

        // ─── Order type (Sales Orders / Invoices) ─────────────────────────────

        private async void RbSalesOrders_Checked(object sender, RoutedEventArgs e)
        {
            ShowSalesOrderOptions();
            await UpdateCountsAsync();
        }

        private async void RbInvoices_Checked(object sender, RoutedEventArgs e)
        {
            ShowInvoiceOptions();
            await UpdateCountsAsync();
        }

        private void ShowSalesOrderOptions()
        {
            if (rbOriginalOrderQtys != null) rbOriginalOrderQtys.IsEnabled = true;
            if (rbBalanceQtys != null)       rbBalanceQtys.IsEnabled       = true;
            if (pnlChooseSO != null)         pnlChooseSO.Visibility        = Visibility.Visible;
            if (pnlChooseInvoice != null)    pnlChooseInvoice.Visibility   = Visibility.Collapsed;

            if (lblSingleOrderHint != null)
                lblSingleOrderHint.Text = "Select a Sales Order from the dropdown on the left.";
        }

        private void ShowInvoiceOptions()
        {
            if (rbOriginalOrderQtys != null) rbOriginalOrderQtys.IsEnabled = false;
            if (rbBalanceQtys != null)       rbBalanceQtys.IsEnabled       = false;
            if (pnlChooseSO != null)         pnlChooseSO.Visibility        = Visibility.Collapsed;
            if (pnlChooseInvoice != null)    pnlChooseInvoice.Visibility   = Visibility.Visible;

            if (lblSingleOrderHint != null)
                lblSingleOrderHint.Text = "Select an Invoice from the dropdown on the left.";
        }

        // ─── Data loaders ─────────────────────────────────────────────────────

        private async Task LoadSeasonsAsync()
        {
            try
            {
                cmbExistingSeason.ItemsSource = await _productRepo.GetSeasonFromERP();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load seasons: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadPricePointsAsync()
        {
            try
            {
                var pp = await _productRepo.GetPricePointsFromERP();
                cmbPricePoints.ItemsSource      = pp;
                cmbMSRPPricePoints.ItemsSource  = pp;
                cmbPricePointsOrder.ItemsSource = pp;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load price points: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadSalesOrdersAsync()
        {
            try
            {
                cmbSalesOrders.ItemsSource = await _productRepo.GetOrdersFromERP();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load sales orders: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadInvoicesAsync()
        {
            try
            {
                cmbInvoices.ItemsSource = await _productRepo.GetInvoicesForSelectionAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load invoices: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadRecevingLocationRMS()
        {
            try
            {
                cmbReceivingLocation.ItemsSource = await _productRepo.GetReceiveingLocationsFromRMS();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load receiving locations: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadIssueLocationRMS()
        {
            try
            {
                cmbIssueLocation.ItemsSource = await _productRepo.GetIssueLocationsFromRMS();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load issue locations: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task UpdateCountsAsync()
        {
            if (_productRepo == null) return;
            try
            {
                if (rbStyles?.IsChecked == true)
                {
                    var c = await _productRepo.GetStyleCountInfoFromERP();
                    rbAllStyles.Content      = $"All Styles ({c.AllStyleCount})";
                    rbTaggedStyles.Content   = $"Tagged Styles ({c.TaggedStyleCount})";
                    rbUntaggedStyles.Content = $"Untagged Styles ({c.UnTaggedStyleCount})";
                }
                else if (rbOrders?.IsChecked == true)
                {
                    if (rbSalesOrders?.IsChecked == true)
                    {
                        var c = await _productRepo.GetOrderCountInfoFromERP();
                        rbAllOrders.Content      = $"All Sales Orders ({c.AllOrderCount})";
                        rbTaggedOrders.Content   = $"Tagged Sales Orders ({c.TaggedOrderCount})";
                        rbUntaggedOrders.Content = $"Untagged Sales Orders ({c.UnTaggedOrderCount})";
                    }
                    else if (rbInvoices?.IsChecked == true)
                    {
                        var c = await _productRepo.GetInvoiceCountInfoFromERP();
                        rbAllOrders.Content      = $"All Invoices ({c.AllInvoiceCount})";
                        rbTaggedOrders.Content   = $"Tagged Invoices ({c.TaggedInvoiceCount})";
                        rbUntaggedOrders.Content = $"Untagged Invoices ({c.UnTaggedInvoiceCount})";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to update counts: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ─── Input validation ─────────────────────────────────────────────────

        private bool ValidateTransferInput(out string errorMessage)
        {
            errorMessage = string.Empty;

            if (rbStyles.IsChecked == true)
            {
                if (cmbPricePoints.SelectedValue == null)
                {
                    errorMessage = "Please select the price point.";
                    return false;
                }
            }
            else if (rbOrders.IsChecked == true)
            {
                if (string.IsNullOrEmpty(cmbIssueLocation.SelectedValue?.ToString()) ||
                    string.IsNullOrEmpty(cmbReceivingLocation.SelectedValue?.ToString()))
                {
                    errorMessage = "Please select Issue Location and Receiving Location.";
                    return false;
                }

                bool isOrderSingle = rbOrderSingle.IsChecked == true;

                if (rbSalesOrders.IsChecked == true && isOrderSingle &&
                    !(cmbSalesOrders.SelectedValue is int soId && soId != 0))
                {
                    errorMessage = "Please select a Sales Order from the dropdown.";
                    return false;
                }

                if (rbInvoices.IsChecked == true)
                {
                    if (isOrderSingle && !(cmbInvoices.SelectedValue is int invId && invId != 0))
                    {
                        errorMessage = "Please select an Invoice from the dropdown.";
                        return false;
                    }

                    if (!isOrderSingle && string.IsNullOrEmpty(cmbPricePointsOrder.SelectedValue?.ToString()))
                    {
                        errorMessage = "Please select a Retail Price.";
                        return false;
                    }
                }
            }

            return true;
        }

        // ─── Transfer button ──────────────────────────────────────────────────

        private async void BtnTransfer_Click(object sender, RoutedEventArgs e)
        {
            // Validate before touching the UI — avoids progress-bar flash on errors
            if (!ValidateTransferInput(out string errorMsg))
            {
                MessageBox.Show(errorMsg, "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            btnTransfer.IsEnabled = false;
            btnExit.IsEnabled     = false;
            ProgressSection.Visibility = Visibility.Visible;
            transferProgressBar.Value  = 0;
            progressStatusText.Text    = "Transferring...";

            bool transferSuccess = false;
            long auditId         = 0;

            await _logger.LogAsync("Transfer started.");

            try
            {
                // ── STYLE TRANSFER ────────────────────────────────────────────
                if (rbStyles.IsChecked == true)
                {
                    StyleTransferFilter filter = rbTaggedStyles.IsChecked   == true ? StyleTransferFilter.Tagged
                                               : rbUntaggedStyles.IsChecked == true ? StyleTransferFilter.Untagged
                                                                                    : StyleTransferFilter.All;
                    auditId = await _productRepo.CreateStyleTransferAuditAsync(filter);
                    await _logger.LogAsync($"Bulk style transfer — filter={filter}");
                    transferSuccess = await _productRepo.TransferTagedStyleERPtoRMS(filter, auditId);
                }

                // ── ORDER TRANSFER ────────────────────────────────────────────
                else if (rbOrders.IsChecked == true)
                {
                    string issueLocation     = cmbIssueLocation.SelectedValue!.ToString()!;
                    string receivingLocation = cmbReceivingLocation.SelectedValue!.ToString()!;
                    bool   isOrderSingle     = rbOrderSingle.IsChecked == true;

                    // ── SALES ORDER ───────────────────────────────────────────
                    if (rbSalesOrders.IsChecked == true)
                    {
                        if (isOrderSingle)
                        {
                            int soId = (int)cmbSalesOrders.SelectedValue!;
                            await _logger.LogAsync($"Single SO transfer — SalesOrderId={soId}");
                            transferSuccess = await _productRepo.TransferSingleSalesOrderERPtoRMS(soId, issueLocation, receivingLocation);
                        }
                        else
                        {
                            StyleTransferFilter filter = rbTaggedOrders.IsChecked   == true ? StyleTransferFilter.Tagged
                                                       : rbUntaggedOrders.IsChecked == true ? StyleTransferFilter.Untagged
                                                                                            : StyleTransferFilter.All;
                            await _logger.LogAsync($"Bulk SO transfer — filter={filter}");
                            transferSuccess = await _productRepo.TransferSalesOrdersERPtoRMS(filter, issueLocation, receivingLocation);
                        }
                    }

                    // ── INVOICE ───────────────────────────────────────────────
                    else if (rbInvoices.IsChecked == true)
                    {
                        string retailPrice = cmbPricePointsOrder.SelectedValue?.ToString() ?? "";

                        if (isOrderSingle)
                        {
                            int invId = (int)cmbInvoices.SelectedValue!;
                            await _logger.LogAsync($"Single invoice transfer — InvoiceID={invId}");
                            transferSuccess = await _productRepo.TransferSingleInvoiceERPtoRMS(invId, issueLocation, receivingLocation);
                        }
                        else
                        {
                            StyleTransferFilter invFilter = rbTaggedOrders.IsChecked   == true ? StyleTransferFilter.Tagged
                                                          : rbUntaggedOrders.IsChecked == true ? StyleTransferFilter.Untagged
                                                                                               : StyleTransferFilter.All;
                            await _logger.LogAsync($"Bulk invoice transfer — filter={invFilter}");
                            transferSuccess = await _productRepo.TransferTagedInvoiceERPtoRMS(invFilter, issueLocation, receivingLocation, retailPrice, "Sales Order Price");
                        }
                    }
                }

                // ── Progress animation ────────────────────────────────────────
                if (transferSuccess)
                {
                    for (int i = 0; i <= 100; i++)
                    {
                        transferProgressBar.Value = i;
                        await Task.Delay(8);
                    }
                    await _logger.LogAsync("Transfer completed successfully.");
                }
                else
                {
                    await _logger.LogAsync("Transfer returned false — check previous errors.");
                }

                if (auditId > 0)
                {
                    await _productRepo.UpdateStyleTransferAuditAsync(auditId, transferSuccess,
                        transferSuccess ? null : "Transfer returned false", 0, 0);
                }
            }
            catch (Exception ex)
            {
                await _logger.LogAsync("Transfer failed with exception.", ex);

                if (auditId > 0)
                    await _productRepo.UpdateStyleTransferAuditAsync(auditId, false, ex.Message, 0, 0);

                MessageBox.Show($"Transfer failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ProgressSection.Visibility = Visibility.Collapsed;
                btnTransfer.IsEnabled      = true;
                btnExit.IsEnabled          = true;
            }

            MessageBox.Show(
                transferSuccess ? "Transfer completed successfully!" : "Transfer failed.",
                transferSuccess ? "Success" : "Error",
                MessageBoxButton.OK,
                transferSuccess ? MessageBoxImage.Information : MessageBoxImage.Error);
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Window.GetWindow(this)?.Close();
        }
    }
}
