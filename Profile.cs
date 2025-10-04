using ISTN3AS.Helpers;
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
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;

namespace ESCORT_TRANSPORTATION_MANAGEMENT_SYSTEM
{
    public partial class ProfilePage : Form
    {
        private string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;User ID=WstGrp8;Password=7gabb";
        string email = Session.Username;
        
        public ProfilePage()
        {
            
            InitializeComponent();
           
           
        }

        private void LoadDriverProfile()
        {
            

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"SELECT [Driver Name], [Driver Email], [License Number], [Phone Number], Gender 
                         FROM Driver 
                         WHERE [Driver Email] = @Email";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);  

                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtName.Text = reader["Driver Name"].ToString();
                            txtEmail.Text = reader["Driver Email"].ToString();
                            txtLicNum.Text = reader["License Number"].ToString();
                            txtCell.Text = reader["Phone Number"].ToString();
                            comboGender.Text = reader["Gender"].ToString();
                        }
                        else
                        {
                            txtName.Text = "";
                            txtEmail.Text = email; // Pre-fill with session email
                            txtLicNum.Text = "";
                            txtCell.Text = "";
                            comboGender.SelectedIndex = -1;
                        }
                    }
                }
            }
        }






        private void Form1_Load(object sender, EventArgs e)
        {

        }
        Form DriverHP;
        public ProfilePage(Form callingForm)
        {
            InitializeComponent();
            DriverHP = callingForm;
            LoadDriverProfile();
       
        }

        private void button1_Click(object sender, EventArgs e)
        {
            DriverHP.Show(); // show DriverForm again
            this.Hide();

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void lblCell_Click(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {
            // Get values from form fields
            string name = txtName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string license = txtLicNum.Text.Trim();
            string phone = txtCell.Text.Trim();
            string gender = comboGender.Text;

            // Validate all fields before proceeding
            if (string.IsNullOrEmpty(name) ||
                string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(license) ||
                string.IsNullOrEmpty(phone) ||
                string.IsNullOrEmpty(gender))
            {
                MessageBox.Show("Please fill in all fields before updating the profile.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Check if driver exists
                string checkQuery = "SELECT COUNT(*) FROM Driver WHERE [Driver Email] = @Email";
                SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                checkCmd.Parameters.AddWithValue("@Email", email);
                int exists = (int)checkCmd.ExecuteScalar();

                if (exists > 0)
                {
                    // Update existing
                    string updateQuery = @"
                UPDATE Driver
                SET [Driver Name] = @Name,
                    [License Number] = @License,
                    [Phone Number] = @Phone,
                    Gender = @Gender
                WHERE [Driver Email] = @Email";

                    SqlCommand updateCmd = new SqlCommand(updateQuery, conn);
                    updateCmd.Parameters.AddWithValue("@Name", name);
                    updateCmd.Parameters.AddWithValue("@License", license);
                    updateCmd.Parameters.AddWithValue("@Phone", phone);
                    updateCmd.Parameters.AddWithValue("@Gender", gender);
                    updateCmd.Parameters.AddWithValue("@Email", email);

                    updateCmd.ExecuteNonQuery();
                    MessageBox.Show("Profile updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // Insert new
                    string insertQuery = @"
                INSERT INTO Driver ([Driver Name], [Driver Email], [License Number], [Phone Number], Gender)
                VALUES (@Name, @Email, @License, @Phone, @Gender)";

                    SqlCommand insertCmd = new SqlCommand(insertQuery, conn);
                    insertCmd.Parameters.AddWithValue("@Name", name);
                    insertCmd.Parameters.AddWithValue("@Email", email);
                    insertCmd.Parameters.AddWithValue("@License", license);
                    insertCmd.Parameters.AddWithValue("@Phone", phone);
                    insertCmd.Parameters.AddWithValue("@Gender", gender);

                    insertCmd.ExecuteNonQuery();
                    MessageBox.Show("Profile created successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

    }
}
