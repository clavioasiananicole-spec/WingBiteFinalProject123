using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WingBiteFinalProject
{
    public partial class Order_status_or_order_dispatch : Form
    {
        string connString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=WingBiteDB;Integrated Security=True;Encrypt=false";
        private int _orderID;

        public Order_status_or_order_dispatch(int orderID)
        {
            InitializeComponent();
            _orderID = orderID;

            // Awtomatikong pinapatakbo ang pagkuha ng data pagkabukas na pagkabukas ng form!
            LoadOrderDetails();
        }

        private void LoadOrderDetails()
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // 1. KUKUHA NG HEADER INFORMATION (Order #, Time Placed, Current Status)
                string orderQuery = "SELECT OrderID, TimePlaced, orderstatus FROM ordersTBL WHERE OrderID = @orderID";
                SqlCommand cmd = new SqlCommand(orderQuery, conn);
                cmd.Parameters.AddWithValue("@orderID", _orderID);
                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    lblOrderNumHere.Text = reader["OrderID"].ToString();
                    lblTimePlacedHere.Text = Convert.ToDateTime(reader["TimePlaced"]).ToString("MM/dd/yyyy hh:mm tt");
                    lblCurrentStatus.Text = reader["orderstatus"].ToString();
                }
                reader.Close();

                // 2. KUKUHA NG BREAKDOWN NG PAGKAIN MULA SA SALESTBL AT PRODUCTSTBL
                // TANDAAN: 'prod_ID' ang kolum sa salesTBL mo, at 'productID' naman sa productsTBL.
                string itemsQuery = @"SELECT p.productName, od.quantity, od.unitPrice, (od.quantity * od.unitPrice) AS Total
                              FROM salesTBL od
                              INNER JOIN productsTBL p ON od.prod_ID = p.productID
                              WHERE od.OrderID = @orderID";

                SqlCommand itemsCmd = new SqlCommand(itemsQuery, conn);
                itemsCmd.Parameters.AddWithValue("@orderID", _orderID);
                SqlDataReader itemsReader = itemsCmd.ExecuteReader(); // HINDI NA ITO MAGC-CRASH NGAYON!

                txtItems.Clear(); // Linisin ang malaking green textbox bago lagyan ng bago
                bool mayLaman = false;

                while (itemsReader.Read())
                {
                    mayLaman = true;

                    // Kinukuha natin gamit ang eksaktong pangalan mula sa SELECT clause sa itaas
                    string pName = itemsReader["productName"].ToString();
                    string qty = itemsReader["quantity"].ToString();
                    string price = itemsReader["unitPrice"].ToString();
                    string total = itemsReader["Total"].ToString();

                    txtItems.AppendText($"{pName} x{qty} - ₱{price} (Total: ₱{total}){Environment.NewLine}");
                }
                itemsReader.Close();

                // Kung walang nakitang pagkain para sa Order ID na ito sa salesTBL
                if (!mayLaman)
                {
                    txtItems.Text = "Babala: Walang nakitang listahan ng flavors para sa Order ID na ito sa loob ng 'salesTBL'.";
                }
            }
        }

        private void UpdateOrderStatus(string newStatus)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    string updateOrder = "UPDATE ordersTBL SET orderstatus = @status WHERE OrderID = @orderID";
                    SqlCommand cmd1 = new SqlCommand(updateOrder, conn, transaction);
                    cmd1.Parameters.AddWithValue("@status", newStatus);
                    cmd1.Parameters.AddWithValue("@orderID", _orderID);
                    cmd1.ExecuteNonQuery();

                    string updateQueue = "UPDATE kitchenTBL SET status = @status WHERE OrderID = @orderID";
                    SqlCommand cmd2 = new SqlCommand(updateQueue, conn, transaction);
                    cmd2.Parameters.AddWithValue("@status", newStatus);
                    cmd2.Parameters.AddWithValue("@orderID", _orderID);
                    cmd2.ExecuteNonQuery();

                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            lblCurrentStatus.Text = newStatus;
            MessageBox.Show($"Order marked as {newStatus}.", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnMarkPreparing_Click_1(object sender, EventArgs e)
        {
            UpdateOrderStatus("Preparing");
        }

        private void btnMarkCompleted_Click(object sender, EventArgs e)
        {
            UpdateOrderStatus("Completed");
        }

        private void btnMarkServing_Click(object sender, EventArgs e)
        {
            UpdateOrderStatus("Serving");
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Kitchen_Queue_Display kitchen = new Kitchen_Queue_Display();
            kitchen.Show();
            this.Hide();
        }
    }
}