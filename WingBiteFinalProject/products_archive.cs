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
    public partial class products_archive : Form
    {
        string connString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=WingBiteDB;Integrated Security=True;Encrypt=false";
        private int selectedInventoryID = -1;

        public products_archive()
        {
            InitializeComponent();
            this.Load += new System.EventHandler(this.Inventory_archive_Load);
            this.dgvarchive.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvarchive_CellClick);
        }

        private void Inventory_archive_Load(object sender, EventArgs e)
        {
            LoadArchivedInventory();
        }

        public void LoadArchivedInventory()
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                try
                {
                    conn.Open();
                    string query = @"SELECT productID, productName, category, price, currentstock 
                     FROM productsTBL 
                     WHERE isArchive = 1 
                     ORDER BY productID DESC";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    dgvarchive.DataSource = dt;

                    if (dgvarchive.Columns["productID"] != null)
                    {
                        dgvarchive.Columns["productID"].Visible = false;
                    }

                    dgvarchive.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading archived items: " + ex.Message);
                }
            }
        }

        private void dgvarchive_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvarchive.Rows[e.RowIndex];

                if (row.Cells["productname"].Value != DBNull.Value && row.Cells["productID"].Value != null)
                {
                    int selectedProductID = Convert.ToInt32(row.Cells["productID"].Value);
                }
            }
        }

        private void btnDisplay_Click_1(object sender, EventArgs e)
        {
            if (selectedInventoryID == -1)
            {
                MessageBox.Show("Please select a product from the list to restore.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult dr = MessageBox.Show("Are you sure you want to restore this product back to the Active Menu?",
                                              "Confirm Restore", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (dr == DialogResult.Yes)
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    try
                    {
                        conn.Open();
                        string updateQuery = "UPDATE productsTBL SET isArchive = 0 WHERE productID = @PID";

                        using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@PID", selectedInventoryID);
                            cmd.ExecuteNonQuery();
                        }

                        MessageBox.Show("Product restored successfully! It will now appear on your menu.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        LoadArchivedInventory();
                        selectedInventoryID = -1;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error restoring product: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
        private void btnDeletePermanent_Click_1(object sender, EventArgs e)
        {
            if (dgvarchive.SelectedRows.Count > 0)
            {
                int selectedID = Convert.ToInt32(dgvarchive.SelectedRows[0].Cells["productID"].Value);

                DialogResult dr = MessageBox.Show("WARNING: All data (Inventory and Sales) related to this product will be deleted permanently. This cannot be undone. Continue?",
                                                  "PERMANENT DELETE", MessageBoxButtons.YesNo, MessageBoxIcon.Error);

                if (dr == DialogResult.Yes)
                {
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        conn.Open();
                        SqlTransaction trans = conn.BeginTransaction();

                        try
                        {
                            SqlCommand cmd1 = new SqlCommand("DELETE FROM inventoryTBL WHERE productID = @PID", conn, trans);
                            cmd1.Parameters.AddWithValue("@PID", selectedID);
                            cmd1.ExecuteNonQuery();

                            SqlCommand cmd2 = new SqlCommand("DELETE FROM productsTBL WHERE productID = @PID", conn, trans);
                            cmd2.Parameters.AddWithValue("@PID", selectedID);
                            cmd2.ExecuteNonQuery();

                            trans.Commit();
                            MessageBox.Show("Record permanently deleted from database.");
                            LoadArchivedInventory();
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            MessageBox.Show("Error: Failed to delete the record. " + ex.Message);
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show("Please select a product to permanently delete.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ResetSelection()
        {
            selectedInventoryID = -1;
        }

        private void dgvarchive_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvarchive.Rows[e.RowIndex];
                if (row.Cells["productID"].Value != null)
                {
                    selectedInventoryID = Convert.ToInt32(row.Cells["productID"].Value);
                }
            }
        }

        private void btnBack_Click_1(object sender, EventArgs e)
        {
            Menu_or_Product_Module menuForm = new Menu_or_Product_Module();
            menuForm.Show();
            this.Hide();
        }

        private void products_archive_Load(object sender, EventArgs e)
        {
            LoadArchivedInventory();
        }
    }
}