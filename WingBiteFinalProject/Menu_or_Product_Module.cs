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
    public partial class Menu_or_Product_Module : Form
    {

        string connString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=WingBiteDB;Integrated Security=True;Encrypt=false";
        public Menu_or_Product_Module()
        {
            InitializeComponent();
        }


        private void Menu_or_Product_Module_Load(object sender, EventArgs e)
        {
            LoadProductsFromDatabase();
            LoadCategory();
            SetupProductGrid();
            LoadAllProducts();
        }

        public void LoadProductsFromDatabase()
        {
            ProductData.products.Clear();
            SystemData.Products.Clear();

            // Ginagamit natin ang LEFT JOIN para masiguro na kahit may isyu sa inventoryTBL, 
            // lalabas pa rin ang product mula sa parent (productsTBL).
            string query = @"SELECT productID, productName, category, price, currentstock, ProductsSold 
                 FROM productsTBL 
                 WHERE isArchive = 0";


            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        conn.Open();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                Product product = new Product();

                                product.ProductID = Convert.ToInt32(reader["productID"]);
                                product.ProductName = reader["productName"].ToString();
                                product.Category = reader["category"].ToString();
                                product.Price = Convert.ToDecimal(reader["price"]);

                                // Siguraduhin na 'currentstock' ang tawag mo base sa schema mo
                                product.Stock = reader["currentstock"] == DBNull.Value ? 0 : Convert.ToInt32(reader["currentstock"]);
                                product.ProductsSold = reader["ProductsSold"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ProductsSold"]);

                                ProductData.products.Add(product);
                                SystemData.Products.Add(product);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading menu: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadCategory()
        {
            cmbFilterCategory.Items.Clear();

            foreach (string cat in CategoryManager.CustomCategories)
            {
                if (!cmbFilterCategory.Items.Contains(cat))
                    cmbFilterCategory.Items.Add(cat);
            }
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
                            if (!cmbFilterCategory.Items.Contains(dbCat))
                                cmbFilterCategory.Items.Add(dbCat);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading categories: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                }
            }
        }

        private void SetupProductGrid()
        {
            dgvProducts.DataSource = null;
            dgvProducts.Columns.Clear();
            dgvProducts.AllowUserToAddRows = false;
            dgvProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvProducts.MultiSelect = false;

            dgvProducts.Columns.Add("ProductID", "Product ID");
            dgvProducts.Columns.Add("ProductName", "Product Name");
            dgvProducts.Columns.Add("Category", "Category");
            dgvProducts.Columns.Add("Price", "Price");
            dgvProducts.Columns.Add("Stock", "Current Stock");
            dgvProducts.Columns.Add("ProductsSold", "Products Sold");

            dgvProducts.Columns["ProductID"].Visible = false;

            dgvProducts.Columns["Price"].DefaultCellStyle.Format = "C2";
            dgvProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        public void LoadAllProducts()
        {
            dgvProducts.Rows.Clear();
            foreach (Product product in ProductData.products)
            {
                dgvProducts.Rows.Add(
                    product.ProductID,
                    product.ProductName,
                    product.Category,
                    product.Price,
                    product.Stock,
                    product.ProductsSold);
            }
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            string searchProduct = txtSearchProduct.Text.Trim().ToLower();
            dgvProducts.Rows.Clear();
            bool found = false;
            if (searchProduct == "")
            {
                LoadAllProducts();
                return;
            }
            foreach (Product product in ProductData.products)
            {
                if (product.ProductName.ToLower().Contains(searchProduct))
                {
                    dgvProducts.Rows.Add(
                        product.ProductID,
                        product.ProductName,
                        product.Category,
                        product.Price,
                        product.Stock,
                        product.ProductsSold);
                    found = true;
                }
            }
            if (found == false)
            {
                MessageBox.Show("Product does not exist.", "Search Result", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadAllProducts();
            }
        }

        private void cmbFilterCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbFilterCategory.SelectedIndex == -1)
            {
                LoadAllProducts();
                return;
            }
            string selectedCategory = cmbFilterCategory.SelectedItem.ToString();
            dgvProducts.Rows.Clear();

            foreach (Product product in ProductData.products)
            {
                if (product.Category == selectedCategory)
                {
                    dgvProducts.Rows.Add(
                        product.ProductID,
                        product.ProductName,
                        product.Category,
                        product.Price,
                        product.Stock,
                        product.ProductsSold);
                }
            }
        }

        private void btnAddProduct_Click(object sender, EventArgs e)
        {
            Add_Product add = new Add_Product();
            add.Show();
            this.Hide();
        }

        private void btnUpdateProduct_Click(object sender, EventArgs e)
        {
            Edit_Product_Search update = new Edit_Product_Search(this);
            update.Show();
            this.Hide();
        }

        private void btnDeleteProduct_Click(object sender, EventArgs e)
        {
            if (dgvProducts.SelectedRows.Count == 0) return;

            // Add verification dialog
            DialogResult dr = MessageBox.Show("Are you sure you want to move this product to the archive?",
                                              "Confirm Archive", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (dr == DialogResult.Yes)
            {
                int selectedID = Convert.ToInt32(dgvProducts.SelectedRows[0].Cells[0].Value);
                string archiveQuery = "UPDATE productsTBL SET isArchive = 1 WHERE productID = @PID";

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    try
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand(archiveQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@PID", selectedID);
                            cmd.ExecuteNonQuery();
                        }

                        LoadProductsFromDatabase();
                        LoadAllProducts();
                        MessageBox.Show("Product moved to archive successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error archiving product: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Main_Page main = new Main_Page();
            main.Show();
            this.Hide();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            dgvProducts.DataSource = null;
            SetupProductGrid();
            LoadAllProducts();
        }

        private void dgvProducts_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        }

        private void btnAddCategory_Click(object sender, EventArgs e)
        {
            panel1.Visible = true;
        }

        private void btnConfirm_Click(object sender, EventArgs e)
        {
            string newCat = txtNewCategory.Text.Trim();
            if (!string.IsNullOrEmpty(newCat))
            {
                CategoryManager.SaveCategory(newCat);
                MessageBox.Show("Category saved!");
                LoadCategory();
                panel1.Visible = false;
                txtNewCategory.Clear();
            }
        }


        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Cancel adding new category?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                panel1.Visible = false;
                txtNewCategory.Clear();
            }
        }

        private void btnArchive_Click(object sender, EventArgs e)
        {
            products_archive archiveForm = new products_archive();
            archiveForm.ShowDialog();
            this.Show();
        }
    }
}