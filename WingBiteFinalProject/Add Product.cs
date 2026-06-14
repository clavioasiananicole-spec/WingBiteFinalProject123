using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WingBiteFinalProject;

namespace WingBiteFinalProject
{
    public partial class Add_Product : Form
    {
        // Default parameterless constructor
        public Add_Product()
        {
            InitializeComponent();
        }

        string connString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=WingBiteDB;Integrated Security=True;Encrypt=false";
        private Menu_or_Product_Module _mainForm;

        private void btnBack_Click(object sender, EventArgs e)
        {
            Menu_or_Product_Module menuForm = new Menu_or_Product_Module();
            menuForm.ShowDialog();
            this.Hide();
        }

        private void Add_Product_Load(object sender, EventArgs e)
        {
            LoadCategories();
        }

        private void btnSubmit_Click_1(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtProductName.Text.Trim()) || cmbCategory.SelectedItem == null || string.IsNullOrEmpty(txtUnit.Text.Trim()) || string.IsNullOrEmpty(txtPrice.Text.Trim()))
            {
                MessageBox.Show("Please fill out all fields.");
                return;
            }

            string selectedCategory = cmbCategory.SelectedItem.ToString();
            string productName = txtProductName.Text.Trim();
            int qty = int.Parse(txtUnit.Text.Trim()); // Note: Hindi mo ito ginamit sa INSERT, idagdag kung kailangan
            decimal price = decimal.Parse(txtPrice.Text.Trim());

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();
                try
                {
                    string insertProduct = "INSERT INTO productsTBL (productName, category, price, isArchive) VALUES (@Name, @Cat, @Price, 0); SELECT SCOPE_IDENTITY();";

                    SqlCommand cmd1 = new SqlCommand(insertProduct, conn, transaction);
                    cmd1.Parameters.AddWithValue("@Name", productName);
                    cmd1.Parameters.AddWithValue("@Cat", selectedCategory);
                    cmd1.Parameters.AddWithValue("@Price", price);

                    int newProductID = Convert.ToInt32(cmd1.ExecuteScalar());

                    // 2. Insert sa Child (InventoryTBL)
                    string insertInventory = "INSERT INTO inventoryTBL (productID, category, currentstock, dateReceived) VALUES (@PID, @Cat, @Qty, GETDATE())";
                    SqlCommand cmd2 = new SqlCommand(insertInventory, conn, transaction);
                    cmd2.Parameters.AddWithValue("@PID", newProductID);
                    cmd2.Parameters.AddWithValue("@Cat", selectedCategory);
                    cmd2.Parameters.AddWithValue("@Qty", qty); // Isinama na natin ang initial quantity
                    cmd2.ExecuteNonQuery();

                    transaction.Commit();
                    MessageBox.Show("Product and Inventory added successfully!");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("Error: " + ex.Message);
                }
            }
        }
        private void LoadCategories()
        {
            cmbCategory.Items.Clear(); // o cmbFilterCategory.Items.Clear()

            // 1. I-load ang mga Permanent Categories mula sa Manager
            foreach (string cat in CategoryManager.CustomCategories)
            {
                if (!cmbCategory.Items.Contains(cat))
                    cmbCategory.Items.Add(cat);
            }

            // 2. I-load ang mga categories na nasa database (para sa mga extra categories)
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string query = "SELECT DISTINCT category FROM ProductsTBL WHERE category IS NOT NULL AND category <> ''";
                SqlCommand cmd = new SqlCommand(query, conn);
                try
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dbCat = reader["category"].ToString();
                            if (!cmbCategory.Items.Contains(dbCat))
                                cmbCategory.Items.Add(dbCat);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading categories: " + ex.Message);

                }
            }
        }

        private void txtInventoryID_TextChanged(object sender, EventArgs e)
        {
        }

        public void ClearAllFields()
        {
            txtProductName.Clear();
            txtPrice.Clear();

            // FIX: Ginamit ang SelectedIndex para burahin ang pagkakapili sa ComboBox nang maayos
            cmbCategory.SelectedIndex = -1;

            txtUnit.Clear();
        }

        private void Add_Product_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                // Pinipigilan ang Windows alert tone kapag pinindot ang Enter key
                e.SuppressKeyPress = true;
                // Awtomatikong nililipat ang active state cursor sa kasunod na item form index
                this.SelectNextControl(this.ActiveControl, true, true, true, true);
            }
        }
    }
}
