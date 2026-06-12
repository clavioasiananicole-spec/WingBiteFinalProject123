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

        string connString = "Server=YJAIXX_COLIE\\SQLEXPRESS;Database=WingBiteDB;Trusted_Connection=True;Encrypt=false";
        private Menu_or_Product_Module _mainForm;

        // Constructor para tanggapin ang Main Form reference
        public Add_Product(Menu_or_Product_Module mainForm)
        {
            InitializeComponent();
            _mainForm = mainForm;
        }

        private bool DoesInventoryIDExist(int id)
        {
            string checkQuery = "SELECT COUNT(1) FROM inventoryTBL WHERE inventoryID = @ID";
            using (SqlConnection conn = new SqlConnection(connString))
            {
                try
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand(checkQuery, conn);
                    cmd.Parameters.AddWithValue("@ID", id);
                    int count = Convert.ToInt32(cmd.ExecuteScalar());
                    return count > 0;
                }
                catch
                {
                    return false;
                }
            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Menu_or_Product_Module menuForm = new Menu_or_Product_Module();
            menuForm.ShowDialog();
            this.Hide();
        }

        private void Add_Product_Load(object sender, EventArgs e)
        {
        }

        private void btnSubmit_Click_1(object sender, EventArgs e)
        {
            // Validation para sa mga walang laman na controls
            if (string.IsNullOrEmpty(txtProductName.Text.Trim()) || cmbCategory.SelectedItem == null ||
                string.IsNullOrEmpty(txtUnit.Text.Trim()) || string.IsNullOrEmpty(txtPrice.Text.Trim()) ||
                string.IsNullOrEmpty(txtInventoryID.Text.Trim()))
            {
                MessageBox.Show("Please fill out all fields.");
                ClearAllFields();
                return;
            }

            if (!int.TryParse(txtInventoryID.Text.Trim(), out int inventoryID))
            {
                MessageBox.Show("Invalid Inventory ID.");
                ClearAllFields();
                return;
            }

            int qtyToDeduct = int.Parse(txtUnit.Text.Trim());
            string selectedCategory = cmbCategory.SelectedItem.ToString();

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();
                try
                {
                    // Check kung may product match sa Inventory na HINDI naka-archive
                    string checkQuery = @"SELECT currentstock, category 
                                         FROM inventoryTBL 
                                         WHERE inventoryID = @ID 
                                         AND (isArchied = 0 OR isArchied IS NULL)";

                    SqlCommand cmdCheck = new SqlCommand(checkQuery, conn, transaction);
                    cmdCheck.Parameters.AddWithValue("@ID", inventoryID);

                    using (SqlDataReader reader = cmdCheck.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            MessageBox.Show("Inventory ID does not exist or the product is currently archived.");
                            reader.Close();
                            transaction.Rollback();
                            ClearAllFields();
                            return;
                        }

                        int currentStock = Convert.ToInt32(reader["currentstock"]);
                        string invCategory = reader["category"].ToString();
                        reader.Close();

                        // =========================================================================
                        // CRITICAL FIX FOR CATEGORY MISMATCH
                        // Tinatanggal ang unnecessary spaces at ginagawang Case-Insensitive ang string logic
                        // =========================================================================
                        if (!invCategory.Trim().Equals(selectedCategory.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            MessageBox.Show($"Category mismatch.\n\nDatabase says: '{invCategory.Trim()}'\nYou selected: '{selectedCategory.Trim()}'",
                                            "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            transaction.Rollback();
                            ClearAllFields();
                            return;
                        }

                        if (currentStock < qtyToDeduct)
                        {
                            MessageBox.Show("Insufficient stock.");
                            transaction.Rollback();
                            ClearAllFields();
                            return;
                        }
                    }

                    // Check para sa duplicate records sa productsTBL
                    string checkDup = "SELECT COUNT(1) FROM productsTBL WHERE InventoryID = @ID";
                    SqlCommand cmdDup = new SqlCommand(checkDup, conn, transaction);
                    cmdDup.Parameters.AddWithValue("@ID", inventoryID);

                    if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                    {
                        MessageBox.Show("Inventory ID already exists in the product list.");
                        transaction.Rollback();
                        ClearAllFields();
                        return;
                    }

                    // Check kung umiiral na ang Product Name sa system (Case-Insensitive gamit ang LOWER)
                    string checkNameQuery = "SELECT COUNT(1) FROM productsTBL WHERE LOWER(ProductName) = @Name";
                    SqlCommand cmdCheckName = new SqlCommand(checkNameQuery, conn, transaction);
                    cmdCheckName.Parameters.AddWithValue("@Name", txtProductName.Text.Trim().ToLower());

                    if (Convert.ToInt32(cmdCheckName.ExecuteScalar()) > 0)
                    {
                        MessageBox.Show("Product name already exists.");
                        transaction.Rollback();
                        ClearAllFields();
                        return;
                    }

                    // I-update ang raw stock counts sa inventoryTBL at baguhin ang timestamp
                    string updateInv = "UPDATE inventoryTBL SET currentstock = currentstock - @Qty, lastupdated = GETDATE() WHERE inventoryID = @ID";
                    SqlCommand cmdUpd = new SqlCommand(updateInv, conn, transaction);
                    cmdUpd.Parameters.AddWithValue("@Qty", qtyToDeduct);
                    cmdUpd.Parameters.AddWithValue("@ID", inventoryID);
                    cmdUpd.ExecuteNonQuery();

                    // I-insert ang bagong deployment record papuntang productsTBL
                    string insertQuery = "INSERT INTO productsTBL (InventoryID, ProductName, category, currentstock, price) VALUES (@ID, @Name, @Cat, @Qty, @Price)";
                    SqlCommand cmdInsert = new SqlCommand(insertQuery, conn, transaction);
                    cmdInsert.Parameters.AddWithValue("@ID", inventoryID);
                    cmdInsert.Parameters.AddWithValue("@Name", txtProductName.Text.Trim());
                    cmdInsert.Parameters.AddWithValue("@Cat", selectedCategory);
                    cmdInsert.Parameters.AddWithValue("@Qty", qtyToDeduct);
                    cmdInsert.Parameters.AddWithValue("@Price", decimal.Parse(txtPrice.Text.Trim()));
                    cmdInsert.ExecuteNonQuery();

                    // I-commit ang transaksyon kapag walang sumabog na constraints
                    transaction.Commit();
                    MessageBox.Show("Product added successfully.");
                    ClearAllFields();

                    if (_mainForm != null) _mainForm.LoadAllProducts();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("Error: " + ex.Message);
                    ClearAllFields();
                }
            }
        }

        private void txtInventoryID_TextChanged(object sender, EventArgs e)
        {
        }

        public void ClearAllFields()
        {
            txtInventoryID.Clear();
            txtProductName.Clear();
            txtPrice.Clear();

            // FIX: Ginamit ang SelectedIndex para burahin ang pagkakapili sa ComboBox nang maayos
            cmbCategory.SelectedIndex = -1;

            txtUnit.Clear();
            txtInventoryID.Focus();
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
