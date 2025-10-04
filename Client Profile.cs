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

namespace ESCORT_TRANSPORTATION_MANAGEMENT_SYSTEM
{
    public partial class Client_Profile : Form
    {
        private readonly string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;" +
           "User ID=WstGrp8;" +
           "Password=7gabb";
        private readonly string username;
        public Client_Profile(string username)
        {
            InitializeComponent();
            this.username = username;
        }

        private void Client_Profile_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) ||
                string.IsNullOrWhiteSpace(txtCI.Text) ||
                cmbType.SelectedIndex == -1)
            {
                MessageBox.Show("Please fill in all fields before saving.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!IsValidContact(txtCI.Text))
            {
                MessageBox.Show("Contact Info must be a valid phone number or email.", "Invalid Contact Info", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int newClientID;
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = @"INSERT INTO Client (Name, [Contact Info], Type) 
                         VALUES (@Name, @Contact, @Type);
                         SELECT SCOPE_IDENTITY();";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", txtName.Text);
                cmd.Parameters.AddWithValue("@Contact", txtCI.Text);
                cmd.Parameters.AddWithValue("@Type", cmbType.SelectedItem.ToString());

                newClientID = Convert.ToInt32(cmd.ExecuteScalar());
            }

            MessageBox.Show("Client created successfully.");


            this.DialogResult = DialogResult.OK;
            this.Tag = newClientID;

            if (this.Owner is Receptionist parentForm)
            {

                parentForm.SelectClient(newClientID);
                parentForm.Show();
            }


            this.Close();
        }
        private bool IsValidContact(string contact)
        {

            if (System.Text.RegularExpressions.Regex.IsMatch(contact, @"^\d{7,10}$"))
                return true;


            try
            {
                var addr = new System.Net.Mail.MailAddress(contact);
                return addr.Address == contact;
            }
            catch
            {
                return false;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            
            this.Close();
        }
    }
}
