//using Login.WstGrp8DataSetTableAdapters;
using ISTN3AS;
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
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using ISTN3AS.Helpers;

namespace ESCORT_TRANSPORTATION_MANAGEMENT_SYSTEM
{
    public partial class Log : Form
    {
        private string connectionString = "Data Source = 146.230.177.46; " +
           "Initial Catalog = WstGrp8; User ID = WstGrp8; Password=7gabb";
        private readonly string username;

        private int currentDriverId;

        public Log(string username)
        {
            InitializeComponent();
            this.username = username;
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (viewPass.Checked)
            {
                Passtxt.UseSystemPasswordChar = false;
            }
            else
            {
                Passtxt.UseSystemPasswordChar = true;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private  void btnLogin_Click(object sender, EventArgs e)
             
        {

            string username = txtEmail.Text.Trim();
            string password = Passtxt.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.");
                return;
            }
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Check if username exists
                    string userCheck = "SELECT Password, Position FROM Users WHERE Username = @Username";
                    SqlCommand checkUserCmd = new SqlCommand(userCheck, connection);
                    checkUserCmd.Parameters.AddWithValue("@Username", username);

                    SqlDataReader reader = checkUserCmd.ExecuteReader();

                    if (!reader.HasRows)
                    {

                        reader.Close();

                        string passCheck = "SELECT COUNT(*) FROM Users WHERE Password = @Password";
                        SqlCommand passCmd = new SqlCommand(passCheck, connection);
                        passCmd.Parameters.AddWithValue("@Password", password);

                        int passExists = (int)passCmd.ExecuteScalar();

                        if (passExists > 0)
                            MessageBox.Show("Invalid username.");
                        else
                            MessageBox.Show("Invalid username and password.");

                        txtEmail.Clear();
                        Passtxt.Clear();
                        return;
                    }


                    reader.Read();
                    string correctPassword = reader["Password"].ToString();
                    string position = reader["Position"].ToString();
                    reader.Close();

                    if (correctPassword != password)
                    {
                        MessageBox.Show("Invalid password.");
                        Passtxt.Clear();
                        return;
                    }
                    Session.Username = username; // username from login textbox

                    // Only for drivers, get the DriverID and UserID
                    if (position.Trim().ToLower() == "driver")
                    {
                        using (SqlCommand cmd = new SqlCommand(
                            "SELECT DriverID, [Driver Email], UserID FROM Driver WHERE UserID = (SELECT UserID FROM Users WHERE Username = @Username)", connection))
                        {
                            cmd.Parameters.AddWithValue("@Username", username);
                            using (SqlDataReader dr = cmd.ExecuteReader())
                            {
                                if (dr.Read())
                                {
                                    Session.UserId = Convert.ToInt32(dr["UserID"]);
                                    Session.Username = dr["Driver Email"].ToString(); // driver email
                                                                                      // Also save DriverID somewhere accessible to Driver form
                                    Session.DriverID = Convert.ToInt32(dr["DriverID"]);
                                }
                            }
                        }
                    }

                    Session.Username = username;
                    OpenDashboard(position);
                    this.Hide();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
        private void OpenDashboard(string Position)
        {
            Form dashboard = null;

            switch (Position.Trim().ToLower())
            {
                case "driver":
                    dashboard = new Driver();
                    break;
                case "manager":
                    dashboard = new Manager(username);
                    break;
                case "client":
                    dashboard = new Receptionist(username);
                    break;
                default:
                    MessageBox.Show("No dashboard available for this position.");
                    return;
            }

            dashboard.Show();
        }

        
    }
}
