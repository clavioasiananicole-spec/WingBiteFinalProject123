using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WingBiteFinalProject
{
    public partial class User_Logout : Form
    {
        private static DateTime? sessionStartTime = null;

        public User_Logout()
        {
            InitializeComponent();

            if (sessionStartTime == null)
            {
                sessionStartTime = DateTime.Now.AddHours(-1);
            }

            lblCurrentUserName.Text = string.IsNullOrEmpty(LoginForm.CurrentUserFullName) ? "Admin" : LoginForm.CurrentUserFullName;
            lblLoginTime.Text = sessionStartTime.Value.ToString("hh:mm tt");
        }

        public static void SetSessionStartTime(DateTime loginTime)
        {
            sessionStartTime = loginTime;
        }




        


        private void btnLogout_Click_1(object sender, EventArgs e)
        {
            LoginForm.CurrentUserID = string.Empty;
            LoginForm.CurrentUserFullName = string.Empty;
            LoginForm.CurrentUserRole = string.Empty;
            sessionStartTime = null;


            LoginForm login = new LoginForm();
            login.Show();


            this.Close();


            if (Application.OpenForms["Main_Page"] != null)
            {
                Application.OpenForms["Main_Page"].Hide();
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Main_Page main = new Main_Page();
            main.Show();
            this.Hide();
        }
    }
}
