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
    public partial class Inventory_Tracking : Form
    {
        string connString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=WingBiteDB;Integrated Security=True;Encrypt=false";
        private int selectedInventoryID = -1;

        public Inventory_Tracking()
        {
            InitializeComponent();

            this.Load += new System.EventHandler(this.Inventory_Tracking_Load_1);
            this.dgvInventory.DataBindingComplete += new System.Windows.Forms.DataGridViewBindingCompleteEventHandler(this.dgvInventory_DataBindingComplete);
        }

        private void Inventory_Tracking_Load_1(object sender, EventArgs e)
        {
            LoadInventory();

        }

        public void LoadInventory()
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                try
                {
                    conn.Open();
                    // Gagamit tayo ng LEFT JOIN para lumabas lahat ng products (kahit archive)
                    string query = @"SELECT 
                            ISNULL(RIGHT('0000' + CAST(i.inventoryID AS VARCHAR), 4), 'N/A') AS [Inventory ID],
                            p.productName AS [Product Name],
                            p.category AS [Category], 
                            ISNULL(CAST(i.currentstock AS VARCHAR), '0') AS [Stock], 
                            CASE 
                                WHEN i.currentstock IS NULL THEN 'N/A'
                                WHEN i.currentstock <= 0 THEN 'Out Of Stock'
                                WHEN i.currentstock <= 10 THEN 'Low Stock'
                                ELSE 'In Stock'
                            END AS [Stock Status],
                            CASE 
                                WHEN p.isArchive = 1 THEN 'In Active'
                                ELSE 'Active'
                            END AS [Product Status],
                            i.dateReceived AS [Date Received]
                         FROM productsTBL p
                         LEFT JOIN inventoryTBL i ON p.productID = i.productID
                         ORDER BY p.productID DESC";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    dgvInventory.DataSource = dt;

                    dgvInventory.Columns["Date Received"].DefaultCellStyle.Format = "MMMM dd, yyyy hh:mm tt";

                    // I-hide ang raw ID kung kailangan
                    if (dgvInventory.Columns.Contains("Inventory ID"))
                        dgvInventory.Columns["Inventory ID"].Visible = false;

                    dgvInventory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    dgvInventory.ClearSelection();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading inventory: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void dgvInventory_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            dgvInventory.ClearSelection();
        }

        private void dgvInventory_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvInventory.Rows[e.RowIndex];
                if (row.Cells["inventoryID"].Value != DBNull.Value && row.Cells["inventoryID"].Value != null)
                {
                    selectedInventoryID = Convert.ToInt32(row.Cells["inventoryID"].Value);
                }
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (dgvInventory.DataSource is DataTable dt)
            {
                dt.DefaultView.RowFilter = string.Format("Category LIKE '%{0}%'", txtSearch.Text.Replace("'", "''"));
            }
            else
            {
                MessageBox.Show("No data available to filter. Please try refreshing the list.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRefresh_Click_1(object sender, EventArgs e)
        {
            txtSearch.Clear();
            if (dgvInventory.DataSource is DataTable dt)
            {
                dt.DefaultView.RowFilter = string.Empty;
            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Main_Page main = new Main_Page();
            main.Show();
            this.Hide();
        }
    }
}