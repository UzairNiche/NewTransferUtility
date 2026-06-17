using NicheTranferUtility.Models;
using System.Windows;

namespace NicheTranferUtility
{
    public partial class ProductRepository
    {
        #region Sales Order Transfer

        public async Task<bool> TransferSalesOrdersERPtoRMS(StyleTransferFilter filter, string issueLocation, string receivingLocation)
        {
            try
            {
                await _soServ.InsertAllSOsFromERP(filter, issueLocation, receivingLocation);
                await _soServ.InsertAllSOLinesFromERP(filter);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sales Order transfer failed: {ex.Message}", "Error");
                return false;
            }
        }

        public async Task<bool> TransferSingleSalesOrderERPtoRMS(int salesOrderId, string issueLocation, string receivingLocation)
        {
            try
            {
                await _soServ.InsertSingleSOAndLinesFromERP(salesOrderId, issueLocation, receivingLocation);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sales Order transfer failed: {ex.Message}", "Error");
                return false;
            }
        }

        #endregion

        #region Invoice Transfer

        public async Task<bool> TransferTagedInvoiceERPtoRMS(StyleTransferFilter filter, string issueLocation, string receivingLocation, string retailPrice, string costPrice)
        {
            try
            {
                await _invoiceServ.InsertAllInvoiceFromERP(filter, issueLocation, receivingLocation);
                await _invoiceServ.InsertAllPOLinesFromERP(filter);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Invoice transfer failed: {ex.Message}", "Error");
                return false;
            }
        }

        public async Task<bool> TransferSingleInvoiceERPtoRMS(int invoiceId, string issueLocation, string receivingLocation)
        {
            try
            {
                await _invoiceServ.InsertSingleInvoiceAndLinesFromERP(invoiceId, issueLocation, receivingLocation);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Invoice transfer failed: {ex.Message}", "Error");
                return false;
            }
        }

        #endregion
    }
}
