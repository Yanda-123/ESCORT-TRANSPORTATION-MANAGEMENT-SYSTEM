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

namespace ESCORT_TRANSPORTATION_MANAGEMENT_SYSTEM
{
    public partial class Query : Form
    {
        private string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;User ID=WstGrp8;Password=7gabb";
        private string vehicleModel;
        private string vehiclePlate;

        Form DriverHP;

        public Query()
        {
            InitializeComponent();
        }

        public Query(Form callingForm, string model, string plate)
        {
            InitializeComponent();
            DriverHP = callingForm;
            vehicleModel = model;
            vehiclePlate = plate;
            lblVehicleModel.Text = vehicleModel;
            lblVehiclePlate.Text = vehiclePlate;
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {

        }
       
        private void Query_Load(object sender, EventArgs e)
        {
        }

        private void btbBack_Click(object sender, EventArgs e)
        {
            DriverHP.Show();
            this.Hide();
        }

        private void btnSubmit_Click_1(object sender, EventArgs e)
        {
            
                string model = vehicleModel.Trim();
                string numberPlate = vehiclePlate.Trim();
                string damageDescription = txtQuery.Text.Trim();

                if (string.IsNullOrEmpty(model) || string.IsNullOrEmpty(numberPlate) || string.IsNullOrEmpty(damageDescription))
                {
                    MessageBox.Show("Missing vehicle details or damage description.");
                    return;
                }

                int vehicleID = -1;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    try
                    {
                        conn.Open();

                        string findVehicleQuery = @"
                SELECT VehicleID 
                FROM Vehicle 
                WHERE CAST([Vehicle Model] AS NVARCHAR(MAX)) = @Model
    AND CAST([Vehicle License Plate] AS NVARCHAR(MAX)) = @NumberPlate";

                    using (SqlCommand cmdFind = new SqlCommand(findVehicleQuery, conn))
                        {
                            cmdFind.Parameters.AddWithValue("@Model", model);
                            cmdFind.Parameters.AddWithValue("@NumberPlate", numberPlate);

                            object result = cmdFind.ExecuteScalar();

                            if (result == null)
                            {
                                MessageBox.Show("Vehicle not found.");
                                return;
                            }

                            vehicleID = Convert.ToInt32(result);
                        }

                        string insertDamageQuery = @"
                INSERT INTO DamageReport (VehicleID, DamageDescription, CurrentTimeStamp, DamageStatus)
                VALUES (@VehicleID, @DamageDescription, @CurrentTimeStamp, @DamageStatus)";

                        using (SqlCommand cmdInsert = new SqlCommand(insertDamageQuery, conn))
                        {
                            cmdInsert.Parameters.AddWithValue("@VehicleID", vehicleID);
                            cmdInsert.Parameters.AddWithValue("@DamageDescription", damageDescription);
                            cmdInsert.Parameters.AddWithValue("@CurrentTimeStamp", DateTime.Now);
                            cmdInsert.Parameters.AddWithValue("@DamageStatus", "Pending");

                            int rowsAffected = cmdInsert.ExecuteNonQuery();

                            if (rowsAffected > 0)
                            {
                                MessageBox.Show("Damage report submitted successfully!");
                                txtQuery.Clear();
                            }
                            else
                            {
                                MessageBox.Show("Failed to submit the damage report.");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error: " + ex.Message);
                    }
                }
            }

        private void txtQuery_TextChanged(object sender, EventArgs e)
        {

        }
    }

    // ✅ Move DamageQueryForm OUTSIDE of Query class
    public partial class DamageQueryForm : Form
    {
        private string vehicleModel;
        private string vehiclePlate;

        public DamageQueryForm(string model, string plate)
        {
            InitializeComponent();
            vehicleModel = model;
            vehiclePlate = plate;
        }


        private void InitializeComponent()
        {
            throw new NotImplementedException();
        }

        // You can use vehicleModel and vehiclePlate in here
    }
}
