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
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Reporting.WinForms;


namespace ESCORT_TRANSPORTATION_MANAGEMENT_SYSTEM
{
    public partial class Manager : Form
    {
        private readonly string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;" +
           "User ID=WstGrp8;" +
           "Password=7gabb";
        private readonly string username;
        private DataTable dtDriver;
        private DataTable dtVehicle;
        private DataTable approvedTripsCache = new DataTable();
        private DataTable completedTripsCache = new DataTable();
        private DataTable cachedTrips;



        public Manager(string username)
        {
            InitializeComponent();
            this.username = username;
            LoadEscortRequests();
            LoadDamageReports();
            LoadEscortTripsAuto();
            LoadDriverAndVehicleData();



            txtInitial.TextChanged += MileageInputsChanged;
            txtFinal.TextChanged += MileageInputsChanged;
            dgvVehicles.CellFormatting += dgvVehicles_CellFormatting;
            dgvDrivers.CellFormatting += dgvDrivers_CellFormatting;
            LoadDriversWithAvailability();




            cmbNewStatus.Items.AddRange(new string[] { "Approved", "In Transit", "Completed", "Cancelled" });
        }
        private void RefreshTrips()
        {
            if (cachedTrips == null)
            {
                cachedTrips = GetTripsFromDatabase(); // Load from DB only once
            }

            cmbTripID.BeginUpdate();
            cmbTripID.DataSource = cachedTrips;
            cmbTripID.DisplayMember = "TripDisplay";
            cmbTripID.ValueMember = "TripID";
            cmbTripID.SelectedIndex = -1;
            cmbTripID.EndUpdate();
        }
        private DataTable GetTripsFromDatabase()
        {
            DataTable dt = new DataTable();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string query = @"
            SELECT e.TripID, 
                   'Trip ' + CAST(e.TripID AS NVARCHAR) + ' - ' + 
                   e.[Start Location] + ' to ' + e.[End Location] + ' - ' + e.Status AS TripDisplay
            FROM Escort e
            LEFT JOIN MileageLog m ON e.TripID = m.TripID
            WHERE e.Status IN ('Approved','Completed') 
              AND (m.TripID IS NULL OR m.[Initial Mileage] IS NULL OR m.[Final Mileage] IS NULL OR m.[Total Mileage] IS NULL)
            ORDER BY e.TripID DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }
            }

            return dt;
        }
        private void UpdateTripsCache()
        {
            DataTable newTrips = GetTripsFromDatabase();

            // Merge only new trips
            foreach (DataRow row in newTrips.Rows)
            {
                bool exists = cachedTrips.AsEnumerable()
                                .Any(r => r.Field<int>("TripID") == row.Field<int>("TripID"));
                if (!exists)
                    cachedTrips.ImportRow(row);
            }

            RefreshTrips();
        }
        private void YourForm_Activated(object sender, EventArgs e)
        {
            LoadEscortTripsAuto();
            RefreshTrips();
        }


        private void Manager_Load(object sender, EventArgs e)
        {
            // TODO: This line of code loads data into the 'wstGrp8DataSet1.Escort' table. You can move, or remove it, as needed.

            // TODO: This line of code loads data into the 'wstGrp8DataSet1.TollgateSlip' table. You can move, or remove it, as needed.
            this.tollgateSlipTableAdapter.Fill(this.wstGrp8DataSet1.TollgateSlip);
            cmbNewStatus.Items.Clear();
            cmbNewStatus.Items.Add("Pending");
            cmbNewStatus.Items.Add("Approved");
            cmbNewStatus.Items.Add("In Transit");
            cmbNewStatus.Items.Add("Completed");
            cmbNewStatus.Items.Add("Cancelled");
            LoadEscortTripsAuto();
            LoadMessagesAndReplies();
            LoadVehicles();
            SearchDriversByStatus("");
            this.tollgateSlipTableAdapter.Fill(this.wstGrp8DataSet1.TollgateSlip);
            SyncEscortTableAndLoadGrid();

            this.reportViewer1.RefreshReport();
            LoadReport("");
        }
        SqlConnection connection = new SqlConnection(@"Data Source=146.230.177.46;Initial Catalog=WstGrp8;" +
        "User ID=WstGrp8;" +
        "Password=7gabb");
        private void LoadReport(string driverName)
        {
            try
            {
                if (connection.State != ConnectionState.Open)
                    connection.Open();

                // Parameterized query
                string query = @"
            SELECT * 
            FROM vw_AllEscortTrips
            WHERE PaymentAmount > 0
              AND Weight IS NOT NULL
              AND Weight > 0
              AND (@DriverName = '' OR DriverName LIKE '%' + @DriverName + '%')";

                // Create command and add parameter
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@DriverName", driverName.Trim());

                SqlDataAdapter d = new SqlDataAdapter(command);
                DataTable dt = new DataTable();
                d.Fill(dt);

                // Bind to ReportViewer
                reportViewer1.LocalReport.DataSources.Clear();
                ReportDataSource source = new ReportDataSource("DataSet1", dt); // RDLC dataset name
                reportViewer1.LocalReport.ReportPath = "EscortReport.rdlc"; // path to RDLC
                reportViewer1.LocalReport.DataSources.Add(source);
                reportViewer1.RefreshReport();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading report: " + ex.Message);
            }
        }


        private void LoadEscortTripsAuto()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string statusFilter = string.IsNullOrWhiteSpace(txtFinal.Text) ? "Approved" : "Completed";

                string query = @"
               SELECT 
                    e.TripID, 
                    'Trip ' + CAST(e.TripID AS NVARCHAR) + ' - ' + 
                    e.[Start Location] + ' to ' + e.[End Location] + ' - ' + e.Status AS TripDisplay
                FROM Escort e
                    INNER JOIN EscortRequest er ON e.RequestID = er.RequestID
                        LEFT JOIN MileageLog m ON e.TripID = m.TripID
                     WHERE e.Status IN ('Approved', 'Completed')
                 AND (
                      m.TripID IS NULL 
                      OR m.[Initial Mileage] IS NULL 
                      OR m.[Final Mileage] IS NULL 
                      OR m.[Total Mileage] IS NULL
                 )
               ORDER BY e.TripID DESC";

                DataTable dt = new DataTable();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }

                cmbTripID.DataSource = dt;
                cmbTripID.DisplayMember = "TripDisplay";
                cmbTripID.ValueMember = "TripID";
                cmbTripID.SelectedIndex = -1;
                cmbTripID.DropDownStyle = ComboBoxStyle.DropDown;
                cmbTripID.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cmbTripID.AutoCompleteSource = AutoCompleteSource.ListItems;
            }
            LoadEscortRequests();
        }



        private void txtInitial_TextChanged(object sender, EventArgs e)
        {
            LoadEscortTripsAuto();
        }

        private void txtFinal_TextChanged(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtFinal.Text))
            {
                LoadEscortTripsAuto();
            }
        }
        private void LoadMessagesAndReplies()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {

                string query = @"
        SELECT
        m.MessageID,
        m.TripID,
        er.StartLocation,
        er.EndLocation,
        m.MessageText AS ManagerMessage,
        m.SentDate AS MessageSent,
        r.ReplyText AS DriverReply,
        r.SentDate AS ReplySent,
        d.[Driver Name] AS DriverName
        FROM Messages m
        INNER JOIN Escort e ON m.TripID = e.TripID
        INNER JOIN EscortRequest er ON e.RequestID = er.RequestID
        INNER JOIN Driver d ON m.DriverID = d.DriverID
        LEFT JOIN Replies r ON m.MessageID = r.MessageID
        ORDER BY m.SentDate DESC";

                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);

                dgvDriverReplies.DataSource = dt;

                // Hide IDs but keep usable in code
                if (dgvDriverReplies.Columns.Contains("MessageID"))
                    dgvDriverReplies.Columns["MessageID"].Visible = false;
                if (dgvDriverReplies.Columns.Contains("TripID"))
                    dgvDriverReplies.Columns["TripID"].Visible = false;

                // Highlight reply status
                foreach (DataGridViewRow row in dgvDriverReplies.Rows)
                {
                    string reply = row.Cells["DriverReply"].Value?.ToString();
                    if (!string.IsNullOrEmpty(reply))
                    {
                        // Driver replied → green
                        row.DefaultCellStyle.BackColor = Color.LightGreen;
                    }
                    else
                    {
                        // No reply → red
                        row.DefaultCellStyle.BackColor = Color.LightCoral;
                    }
                }
            }
        }



        private void MileageInputsChanged(object sender, EventArgs e)
        {
            if (int.TryParse(txtInitial.Text.Trim(), out int initial) &&
                int.TryParse(txtFinal.Text.Trim(), out int final))
            {
                int total = final - initial;
                txtTotalMileage.Text = total >= 0 ? total.ToString() : "0";
            }
            else
            {
                txtTotalMileage.Text = "";
            }
        }
        private void LoadDriverAndVehicleData()
        {
            dtDriver = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                new SqlDataAdapter("SELECT DriverID,[Driver Name] FROM Driver", conn).Fill(dtDriver);
            }

            dtVehicle = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                new SqlDataAdapter("SELECT VehicleID, [Vehicle License Plate] FROM Vehicle", conn).Fill(dtVehicle);
            }
        }


        private void SyncEscortTableAndLoadGrid()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();


                string insertQuery = @"
            INSERT INTO Escort (RequestID, [Start Location], [End Location], Delivery_Date, DriverID, VehicleID, [Trip Actual Distance], Status)
            SELECT 
                r.RequestID,
                r.StartLocation,
                r.EndLocation,
                r.DeliveryDate,
                r.DriverID,
                r.VehicleID,
                NULL,         -- TripActualDistance
               
               r.Status 
            FROM EscortRequest r
            WHERE r.Status = 'Approved' 
              AND NOT EXISTS (
                  SELECT 1 FROM Escort e WHERE e.RequestID = r.RequestID
              )";

                using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                {
                    insertCmd.ExecuteNonQuery();
                }
                string updateQuery = @"
            UPDATE e
            SET e.Status = 
                CASE 
                    WHEN r.Status IN ('Completed', 'Cancelled', 'In Transit', 'Approved') THEN r.Status
                    ELSE e.Status -- Keep current value if status not allowed
                END
            FROM Escort e
            INNER JOIN EscortRequest r ON e.RequestID = r.RequestID
            WHERE r.Status IN ('Completed', 'Cancelled', 'In Transit', 'Approved')
              AND e.Status <> r.Status";
                using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                {
                    updateCmd.ExecuteNonQuery();
                }

                string selectQuery = @"
            SELECT 
                e.TripID,
                e.RequestID,
                e.[Start Location],
                e.[End Location],
                e.[Delivery_Date],
                e.DriverID,
                e.VehicleID,
                e.[Trip Actual Distance],
                e.[Total Amount],
                e.Status
            FROM Escort e";


                using (SqlCommand selectCmd = new SqlCommand(selectQuery, conn))
                {
                    SqlDataAdapter adapter = new SqlDataAdapter(selectCmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    dgvEscortTrips.DataSource = dt;
                }
            }
        }


        public class ImagePreviewForm : Form
        {
            public ImagePreviewForm(Image image)
            {
                this.Text = "Image Preview";
                this.Size = new Size(600, 400);

                PictureBox pictureBox = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    Image = image,
                    SizeMode = PictureBoxSizeMode.Zoom
                };

                this.Controls.Add(pictureBox);
            }
        }

        private void LoadVehicles()
        {
            DataTable table = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"SELECT 
                            v.VehicleID,
                            v.[Vehicle Model],
                            v.[Vehicle License Plate],
                            CASE 
                                WHEN EXISTS (
                                    SELECT 1 FROM EscortRequest er 
                                    WHERE er.VehicleID = v.VehicleID AND er.Status IN ('Approved', 'In Transit')
                                ) THEN 'Assigned'
                                ELSE 'Free'
                            END AS Availability
                         FROM Vehicle v";

                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.Fill(table);
            }

            dgvVehicles.DataSource = table;

        }
        private void LoadDamageReports(string filterQuery = "")
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    string baseQuery = "SELECT reportID, vehicleID, DamageDescription, CurrentTimeStamp," +
                        " DamageStatus FROM DamageReport";
                    string finalQuery = baseQuery + " " + filterQuery;

                    SqlDataAdapter adapter = new SqlDataAdapter(finalQuery, conn);
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    dgvDamageReports.DataSource = table;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading damage reports: " + ex.Message);
            }
        }
        private void LoadEscortRequests()
        {
            DataTable table = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"SELECT er.RequestID, c.Name AS ClientName, er.StartLocation, er.EndLocation,
                             er.DeliveryDate, er.Status, er.Permit, er.[Goods Type], er.DriverID, er.VehicleID
                             FROM EscortRequest er
                             JOIN Client c ON er.ClientID = c.ClientID ORDER BY er.RequestID DESC";


                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.Fill(table);
            }
            dgvEscortRequests.Columns.Clear();

            dgvEscortRequests.AutoGenerateColumns = false;

            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "RequestID",
                HeaderText = "Request ID",
                DataPropertyName = "RequestID",
                ReadOnly = true,
                Width = 60
            });
            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ClientName",
                HeaderText = "Client",
                DataPropertyName = "ClientName",
                ReadOnly = true,
                Width = 120
            });
            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "StartLocation",
                HeaderText = "From",
                DataPropertyName = "StartLocation",
                Width = 150
            });
            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "EndLocation",
                HeaderText = "To",
                DataPropertyName = "EndLocation",
                Width = 150
            });
            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "DeliveryDate",
                HeaderText = "Date",
                DataPropertyName = "DeliveryDate",
                Width = 110
            });
            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Status",
                HeaderText = "Status",
                DataPropertyName = "Status",
                Width = 100
            });
            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Permit",
                HeaderText = "Permit",
                DataPropertyName = "Permit",
                Width = 150
            });

            dgvEscortRequests.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Goods Type",
                HeaderText = "Goods Type",
                DataPropertyName = "Goods Type",
                ReadOnly = true,
                Width = 200
            });
            dgvEscortRequests.DataSource = table;
         

            // Load driver list
            DataTable dtDriver = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
                new SqlDataAdapter("SELECT DriverID,[Driver Name] FROM Driver", conn).Fill(dtDriver);

            var colDriver = new DataGridViewComboBoxColumn()
            {
                Name = "Driver",
                HeaderText = "Driver",
                DataPropertyName = "DriverID",
                DataSource = dtDriver,
                DisplayMember = "Driver Name",
                ValueMember = "DriverID",
                FlatStyle = FlatStyle.Flat
            };
            dgvEscortRequests.Columns.Add(colDriver);

            // Load vehicle list
            DataTable dtVehicle = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
                new SqlDataAdapter("SELECT VehicleID, [Vehicle License Plate] FROM Vehicle", conn).Fill(dtVehicle);

            var colVehicle = new DataGridViewComboBoxColumn()
            {
                Name = "Vehicle",
                HeaderText = "Vehicle",
                DataPropertyName = "VehicleID",
                DataSource = dtVehicle,
                DisplayMember = "Vehicle License Plate",
                ValueMember = "VehicleID",
                FlatStyle = FlatStyle.Flat
            };
            dgvEscortRequests.Columns.Add(colVehicle);

            foreach (DataGridViewRow row in dgvEscortRequests.Rows)
            {
                if (row.IsNewRow) continue; 

                if (row.Cells["Status"].Value?.ToString() == "Completed")
                {
                    row.Cells["Driver"].Value = DBNull.Value;   
                    row.Cells["Vehicle"].Value = DBNull.Value;  // clears combo box 
                }
            }

        }

        private void btnUpdateStatus_Click(object sender, EventArgs e)
        {
            if (dgvEscortRequests.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a request.");
                return;
            }

            DataGridViewRow selectedRow = dgvEscortRequests.SelectedRows[0];

            int requestId = Convert.ToInt32(selectedRow.Cells["RequestID"].Value); // Fix: declare requestId here

            string currentStatus = selectedRow.Cells["Status"].Value?.ToString();
            string selectedStatus = cmbNewStatus.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(selectedStatus))
            {
                MessageBox.Show("Please select a new status.");
                return;
            }

            currentStatus = selectedRow.Cells["Status"].Value?.ToString();
            selectedStatus = cmbNewStatus.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(selectedStatus))
            {
                MessageBox.Show("Please select a new status.");
                return;
            }

            if (currentStatus == selectedStatus)
            {
                MessageBox.Show($"This escort request is already marked as {selectedStatus}.");
                return;
            }
            bool allowed = false;

            if (currentStatus == "Pending" && selectedStatus == "Approved")
                allowed = true;
            else if (currentStatus == "Approved" && (selectedStatus == "In Transit" || selectedStatus == "Pending"))
                allowed = true;
            else if (currentStatus == "In Transit" && (selectedStatus == "Approved" || selectedStatus == "Completed"))
                allowed = true;

            else if (currentStatus == "Completed")
                allowed = false;

            if (!allowed)
            {
                MessageBox.Show($"Cannot move from {currentStatus} to {selectedStatus}.");
                return;
            }

            object driverId = selectedRow.Cells["Driver"].Value;
            object vehicleId = selectedRow.Cells["Vehicle"].Value;

            if (selectedStatus == "Approved" || selectedStatus == "In Transit")
            {
                // Automatically assign driver and vehicle


                var busyDrivers = dgvEscortRequests.Rows
                    .Cast<DataGridViewRow>()
                    .Where(r => r.Index != selectedRow.Index)
                    .Where(r =>
                    {
                        var status = r.Cells["Status"].Value?.ToString();
                        return status == "Approved" || status == "In Transit";
                    })
                    .Select(r => r.Cells["Driver"].Value)
                    .Where(v => v != null && v != DBNull.Value)
                    .Distinct()
                    .ToHashSet();


                var busyVehicles = dgvEscortRequests.Rows
                    .Cast<DataGridViewRow>()
                    .Where(r => r.Index != selectedRow.Index)
                    .Where(r =>
                    {
                        var status = r.Cells["Status"].Value?.ToString();
                        return status == "Approved" || status == "In Transit";
                    })
                    .Select(r => r.Cells["Vehicle"].Value)
                    .Where(v => v != null && v != DBNull.Value)
                    .Distinct()
                    .ToHashSet();

                // Find first available driver from dtDriver not busy
                object assignDriver = null;
                foreach (DataRow dr in dtDriver.Rows)
                {
                    var id = dr["DriverID"];
                    if (!busyDrivers.Contains(id))
                    {
                        assignDriver = id;
                        break;
                    }
                }

                // Find first available vehicle from dtVehicle not busy
                object assignVehicle = null;
                foreach (DataRow vr in dtVehicle.Rows)  // Fixed: use dtVehicle here
                {
                    var id = vr["VehicleID"];
                    if (!busyVehicles.Contains(id))
                    {
                        assignVehicle = id;
                        break;
                    }
                }

                if (assignDriver == null)
                {
                    MessageBox.Show("No available drivers to assign.");
                    return;
                }
                if (assignVehicle == null)
                {
                    MessageBox.Show("No available vehicles to assign.");
                    return;
                }

                // Assign automatically
                selectedRow.Cells["Driver"].Value = assignDriver;
                selectedRow.Cells["Vehicle"].Value = assignVehicle;

                // Update driverId and vehicleId for use in SQL update below
                driverId = assignDriver;
                vehicleId = assignVehicle;
            }

            // Finally, update status in the grid
            selectedRow.Cells["Status"].Value = selectedStatus;

            MessageBox.Show("Driver and vehicle assigned. Escort Request updated .");

            // Now update the database
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                if (selectedStatus == "Approved" || selectedStatus == "In Transit")
                {
                    string checkDriver = @"SELECT COUNT(*) FROM EscortRequest 
                                   WHERE DriverID = @DriverID AND Status IN ('Approved','In Transit') AND RequestID != @RequestID";
                    using (SqlCommand cmdCheckDriver = new SqlCommand(checkDriver, conn))
                    {
                        cmdCheckDriver.Parameters.AddWithValue("@DriverID", driverId);
                        cmdCheckDriver.Parameters.AddWithValue("@RequestID", requestId);
                        int driverBusy = (int)cmdCheckDriver.ExecuteScalar();

                        if (driverBusy > 0)
                        {
                            MessageBox.Show("Driver is already assigned to another approved escort.");
                            return;
                        }
                    }

                    string checkVehicle = @"SELECT COUNT(*) FROM EscortRequest 
                                    WHERE VehicleID = @VehicleID AND Status IN ('Approved', 'In Transit') AND RequestID != @RequestID";
                    using (SqlCommand cmdCheckVehicle = new SqlCommand(checkVehicle, conn))
                    {
                        cmdCheckVehicle.Parameters.AddWithValue("@VehicleID", vehicleId);
                        cmdCheckVehicle.Parameters.AddWithValue("@RequestID", requestId);
                        int vehicleBusy = (int)cmdCheckVehicle.ExecuteScalar();

                        if (vehicleBusy > 0)
                        {
                            MessageBox.Show("Vehicle is already assigned to another approved escort.");
                            return;
                        }
                    }
                }

                string updateQuery = "";
                SqlCommand cmdUpdate = new SqlCommand();
                cmdUpdate.Connection = conn;

                if (selectedStatus == "Completed")
                {
                    updateQuery = @"UPDATE EscortRequest
                            SET Status = @Status, DriverID = NULL, VehicleID = NULL
                            WHERE RequestID = @RequestID";
                    cmdUpdate.CommandText = updateQuery;
                    cmdUpdate.Parameters.AddWithValue("@Status", selectedStatus);
                    cmdUpdate.Parameters.AddWithValue("@RequestID", requestId);
                }
                else if (selectedStatus == "Approved" || selectedStatus == "In Transit")
                {
                    updateQuery = @"UPDATE EscortRequest
                            SET Status = @Status, DriverID = @DriverID, VehicleID = @VehicleID
                            WHERE RequestID = @RequestID";
                    cmdUpdate.CommandText = updateQuery;
                    cmdUpdate.Parameters.AddWithValue("@Status", selectedStatus);
                    cmdUpdate.Parameters.AddWithValue("@DriverID", driverId);
                    cmdUpdate.Parameters.AddWithValue("@VehicleID", vehicleId);
                    cmdUpdate.Parameters.AddWithValue("@RequestID", requestId);
                }
                else
                {
                    updateQuery = @"UPDATE EscortRequest
                            SET Status = @Status
                            WHERE RequestID = @RequestID";
                    cmdUpdate.CommandText = updateQuery;
                    cmdUpdate.Parameters.AddWithValue("@Status", selectedStatus);
                    cmdUpdate.Parameters.AddWithValue("@RequestID", requestId);
                }

                int rowsAffected = cmdUpdate.ExecuteNonQuery();

                if (rowsAffected > 0)
                    MessageBox.Show($"Escort request status updated to {selectedStatus} successfully.");
                else
                    MessageBox.Show("Failed to update escort request.");
            }

            LoadEscortRequests();
            LoadEscortTripsAuto();
        }



        private void dgvEscortRequests_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            string colName = dgvEscortRequests.Columns[e.ColumnIndex].Name;

            if (colName == "Driver" || colName == "Vehicle")
            {
                var status = dgvEscortRequests.Rows[e.RowIndex].Cells["Status"].Value?.ToString();

                if (status == "Approved")
                {

                    e.CellStyle.BackColor = Color.LightGreen;
                }
                else
                {

                    e.CellStyle.BackColor = dgvEscortRequests.DefaultCellStyle.BackColor;
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (dgvDamageReports.SelectedRows.Count > 0)
            {
                int reportID = Convert.ToInt32(dgvDamageReports.SelectedRows[0].Cells["reportID"].Value);

                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();


                        string checkQuery = "SELECT DamageStatus FROM DamageReport WHERE reportID = @ReportID";
                        using (SqlCommand cmdCheck = new SqlCommand(checkQuery, conn))
                        {
                            cmdCheck.Parameters.AddWithValue("@ReportID", reportID);
                            var currentStatus = cmdCheck.ExecuteScalar()?.ToString();

                            if (currentStatus == "Resolved")
                            {
                                MessageBox.Show("This report is already marked as resolved.");
                                return;
                            }
                        }


                        string updateQuery = "UPDATE DamageReport SET DamageStatus = 'Resolved' WHERE reportID = @ReportID";
                        using (SqlCommand cmdUpdate = new SqlCommand(updateQuery, conn))
                        {
                            cmdUpdate.Parameters.AddWithValue("@ReportID", reportID);
                            cmdUpdate.ExecuteNonQuery();
                        }

                        MessageBox.Show("Report marked as resolved.");
                        LoadDamageReports();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error updating report: " + ex.Message);
                }
            }
            else
            {
                MessageBox.Show("Please select a report to mark as resolved.");
            }
        }


        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            string keyword = textBox1.Text.Trim();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"SELECT reportID, VehicleID, DamageDescription, DamageStatus 
                         FROM DamageReport 
                         WHERE DamageStatus LIKE @status";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@status", "%" + keyword + "%");
                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    dgvDamageReports.DataSource = table;
                }
            }
        }

        private void dgvVehicles_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgvVehicles.Rows[e.RowIndex].IsNewRow)
                return;

            var row = dgvVehicles.Rows[e.RowIndex];
            var availability = row.Cells["Availability"].Value?.ToString();

            if (availability == "Free")
            {
                row.DefaultCellStyle.BackColor = Color.LightGreen;
                row.DefaultCellStyle.ForeColor = Color.Black;
            }
            else if (availability == "Assigned")
            {
                row.DefaultCellStyle.BackColor = Color.LightSalmon;
                row.DefaultCellStyle.ForeColor = Color.Black;
            }
        }
        private void LoadDriversWithAvailability()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"
            SELECT d.DriverID, d.[Driver Name], 
                   CASE 
                       WHEN EXISTS (
                           SELECT 1 FROM EscortRequest er 
                           WHERE er.DriverID = d.DriverID 
                             AND er.Status IN ('Approved', 'In Transit')
                       ) THEN 'Unavailable'
                       ELSE 'Available'
                   END AS Availability
            FROM Driver d";

                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                DataTable table = new DataTable();
                adapter.Fill(table);
                dgvDrivers.DataSource = table;
            }
        }

        private void dgvDrivers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvDrivers.Columns[e.ColumnIndex].Name == "Availability" && e.Value != null)
            {
                string availability = e.Value.ToString();

                if (availability == "Available")
                {
                    dgvDrivers.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.LightGreen;
                }
                else if (availability == "Unavailable")
                {
                    dgvDrivers.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.LightCoral;
                }
            }
        }

        private void txtSearchStatus_TextChanged(object sender, EventArgs e)
        {
            string keyword = txtSearchStatus.Text.Trim();
            SearchDriversByStatus(keyword);
        }
        private void SearchDriversByStatus(string statusKeyword)
        {
            DataTable table = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"
            SELECT 
                d.DriverID, 
                d.[Driver Name], 
                CASE 
                    WHEN er.Status IN ('Approved', 'In Transit', 'Completed') THEN 'Unavailable'
                    ELSE 'Available'
                END AS Availability
            FROM 
                Driver d
            LEFT JOIN EscortRequest er 
                ON d.DriverID = er.DriverID 
                AND er.Status IN ('Approved', 'In Transit', 'Completed')
            GROUP BY 
                d.DriverID, d.[Driver Name], er.Status
            HAVING 
                (CASE 
                    WHEN er.Status IN ('Approved', 'In Transit', 'Completed') THEN 'Unavailable'
                    ELSE 'Available'
                END) LIKE @status";

                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@status", "%" + statusKeyword + "%");
                adapter.Fill(table);
            }

            dgvDrivers.DataSource = table;
            dgvDrivers.CellFormatting += dgvDrivers_CellFormatting;
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            string keyword = textBox2.Text.Trim();
            SearchEscortRequests(keyword);
        }
        private void SearchEscortRequests(string keyword)
        {
            DataTable table = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"
            SELECT 
                er.RequestID, 
                c.Name AS ClientName, 
                er.StartLocation, 
                er.EndLocation, 
                er.DeliveryDate, 
                er.Status, 
                er.Permit, 
                er.[Goods Type]
            FROM 
                EscortRequest er
            JOIN 
                Client c ON er.ClientID = c.ClientID
            WHERE 
                CONVERT(VARCHAR, er.DeliveryDate, 23) LIKE @keyword 
                OR er.Status LIKE @keyword";

                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@keyword", "%" + keyword + "%");
                adapter.Fill(table);
            }

            dgvEscortRequests.DataSource = table;
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            openFileDialog1.Filter = "PDF files (.pdf)|.pdf|Image Files (.jpg;.jpeg;.png)|.jpg;.jpeg;.png";
            openFileDialog1.Title = "Select Tollgate Slip";

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                textBox3.Text = openFileDialog1.FileName;
            }
        }

        private void btnUpload_Click(object sender, EventArgs e)
        {
            dgvTollgateSlip.DataSource = null;

            string filePath = textBox3.Text;

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show("Please select a valid file before uploading.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }


            try
            {
                string uploadFolder = Path.Combine(Application.StartupPath, "UploadedSlips");
                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }


                string destFile = Path.Combine(uploadFolder, Path.GetFileName(filePath));
                File.Copy(filePath, destFile, true);

                MessageBox.Show("Tollgate slip uploaded successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Clear the textbox after successful upload
                textBox3.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error uploading file: " + ex.Message, "Upload Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            if (dgvTollgateSlip.Columns.Count < 3)
            {
                MessageBox.Show("DataGridView must have at least 3 columns.");
                return;
            }

            // Prepare row data for all columns, fill empty for others
            object[] rowData = new object[dgvTollgateSlip.Columns.Count];

            for (int i = 0; i < rowData.Length; i++)
            {
                if (i == 3) // column index 3(5th column)
                    rowData[i] = textBox1.Text;
                else
                    rowData[i] = ""; // or null, or default value
            }

            // Add the new row to DataGridView
            dgvTollgateSlip.Rows.Add(rowData);

            if (dgvTollgateSlip.CurrentRow == null)
            {
                MessageBox.Show("Please select a row to insert the image into.");
                return;
            }



            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show("Please select a valid image file.", "Invalid File", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {

                Image image = Image.FromFile(filePath);


                dgvTollgateSlip.CurrentRow.Cells[2].Value = image;


                textBox3.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load image: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvTollgateSlip_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 2)
            {
                var cell = dgvTollgateSlip.Rows[e.RowIndex].Cells[e.ColumnIndex];

                if (cell.Value is Image clickedImage)
                {

                    ImagePreviewForm previewForm = new ImagePreviewForm(clickedImage);
                    previewForm.ShowDialog();

                }
            }
        }

        private void dgvTollgateSlip_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            var grid = sender as DataGridView;
            string rowNumber = (e.RowIndex + 1).ToString();


            grid.Rows[e.RowIndex].Cells[0].Value = rowNumber;
            grid.Rows[e.RowIndex].Cells[1].Value = rowNumber;

            dgvTollgateSlip.RowPostPaint += dgvTollgateSlip_RowPostPaint;

            dgvTollgateSlip.Columns[0].ReadOnly = true;
            dgvTollgateSlip.Columns[1].ReadOnly = true;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            dgvVehicles.DataSource = null;
            dgvVehicles.Rows.Clear();
            LoadVehicles();

        }

        private void button3_Click(object sender, EventArgs e)
        {
            dgvEscortTrips.DataSource = null;
            dgvEscortTrips.Rows.Clear();
            SyncEscortTableAndLoadGrid();


        }

        private void btnMileage_Click(object sender, EventArgs e)
        {
            if (cmbTripID.SelectedValue == null)
            {
                MessageBox.Show("Select a trip first.");
                return;
            }

            int tripId = Convert.ToInt32(cmbTripID.SelectedValue);

            // Parse input mileages
            if (!int.TryParse(txtInitial.Text, out int initialMileage)) initialMileage = 0;
            if (!int.TryParse(txtFinal.Text, out int finalMileage)) finalMileage = 0;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // --- GET START AND END LOCATIONS ---
                string startLoc = "", endLoc = "";
                using (SqlCommand cmdTrip = new SqlCommand(
                    "SELECT StartLocation, EndLocation FROM EscortRequest WHERE RequestID = (SELECT RequestID FROM Escort WHERE TripID = @TripID)", conn))
                {
                    cmdTrip.Parameters.AddWithValue("@TripID", tripId);
                    using (SqlDataReader reader = cmdTrip.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            startLoc = reader["StartLocation"].ToString();
                            endLoc = reader["EndLocation"].ToString();
                        }
                        else
                        {
                            MessageBox.Show("Trip not found.");
                            return;
                        }
                    }
                }

                // --- READ DISTANCES AS DECIMAL (comma as decimal) ---
                decimal companyToStart = 0m, startToEnd = 0m, endToCompany = 0m;

                using (SqlCommand cmdDist = new SqlCommand(@"
            SELECT DistanceToLocationKm 
            FROM CompanyToLocationDistances
            WHERE CompanyLocation = 'Pinetown, Durban' AND LocationName = @City", conn))
                {
                    cmdDist.Parameters.AddWithValue("@City", startLoc);
                    companyToStart = decimal.Parse(cmdDist.ExecuteScalar()?.ToString() ?? "0", new CultureInfo("fr-FR"));
                }

                using (SqlCommand cmdDist = new SqlCommand(@"
            SELECT Distance
            FROM Routes
            WHERE StartLocationID = (SELECT LocationID FROM Locations WHERE CityName = @Start)
              AND EndLocationID = (SELECT LocationID FROM Locations WHERE CityName = @End)", conn))
                {
                    cmdDist.Parameters.AddWithValue("@Start", startLoc);
                    cmdDist.Parameters.AddWithValue("@End", endLoc);
                    startToEnd = decimal.Parse(cmdDist.ExecuteScalar()?.ToString() ?? "0", new CultureInfo("fr-FR"));
                }

                using (SqlCommand cmdDist = new SqlCommand(@"
            SELECT DistanceFromLocationKm
            FROM CompanyToLocationDistances
            WHERE CompanyLocation = 'Pinetown, Durban' AND LocationName = @City", conn))
                {
                    cmdDist.Parameters.AddWithValue("@City", endLoc);
                    endToCompany = decimal.Parse(cmdDist.ExecuteScalar()?.ToString() ?? "0", new CultureInfo("fr-FR"));
                }

                decimal totalPlannedDistance = companyToStart + startToEnd + endToCompany;
                txtCityDistance.Text = totalPlannedDistance.ToString("N2"); // Always show total planned distance

                // --- CHECK IF FINAL MILEAGE ENTERED ---
                bool isFinalEntered = finalMileage > 0;

                if (isFinalEntered && finalMileage < initialMileage)
                {
                    MessageBox.Show("Final mileage cannot be less than initial mileage.");
                    return;
                }

                int totalActualMileage = isFinalEntered ? finalMileage : 0;
                int distanceTraveled = isFinalEntered ? finalMileage - initialMileage : 0;

                // --- SAVE TO MILEAGE LOG ---
                using (SqlCommand cmdSave = new SqlCommand(@"
                    IF EXISTS (SELECT 1 FROM MileageLog WHERE TripID = @TripID)
                        UPDATE MileageLog
                        SET [Initial Mileage] = @InitialMileage,
                            [Final Mileage] = @FinalMileage,
                            [Total Mileage] = @TotalMileage,
                            CityDistance = @PlannedDistance
                        WHERE TripID = @TripID
                    ELSE
                        INSERT INTO MileageLog (TripID, [Initial Mileage], [Final Mileage], [Total Mileage], CityDistance)
                        VALUES (@TripID, @InitialMileage, @FinalMileage, @TotalMileage, @PlannedDistance)", conn))
                {
                    cmdSave.Parameters.AddWithValue("@TripID", tripId);
                    cmdSave.Parameters.AddWithValue("@InitialMileage", initialMileage);
                    cmdSave.Parameters.AddWithValue("@FinalMileage", isFinalEntered ? finalMileage : (object)DBNull.Value);
                    cmdSave.Parameters.AddWithValue("@TotalMileage", isFinalEntered ? finalMileage - initialMileage : (object)DBNull.Value);
                    cmdSave.Parameters.AddWithValue("@PlannedDistance", totalPlannedDistance);
                    cmdSave.ExecuteNonQuery();
                }

                // --- UPDATE TRIP STATUS ---
                string newStatus = isFinalEntered ? "Completed" : "In Transit";
                using (SqlCommand cmdUpdateStatus = new SqlCommand(
                    "UPDATE Escort SET Status = @Status WHERE TripID = @TripID", conn))
                {
                    cmdUpdateStatus.Parameters.AddWithValue("@Status", newStatus);
                    cmdUpdateStatus.Parameters.AddWithValue("@TripID", tripId);
                    cmdUpdateStatus.ExecuteNonQuery();
                }

                // --- TOTAL MILEAGE & OVERDISTANCE WARNING ---
                if (isFinalEntered)
                {
                    txtTotalMileage.Text = distanceTraveled.ToString();
                    int deltaVsPlanned = distanceTraveled - (int)totalPlannedDistance;

                    if (deltaVsPlanned > 25)
                    {
                        DialogResult dlg = MessageBox.Show(
                            $"Total mileage ({totalActualMileage} km) exceeds the planned distance({totalPlannedDistance} km) by {deltaVsPlanned} km. Notify driver?",
                            "Mileage Warning",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning);

                        if (dlg == DialogResult.Yes)
                        {
                            int driverId = 0;
                            using (SqlCommand cmdDriver = new SqlCommand(
                                "SELECT DriverID FROM Escort WHERE TripID = @TripID", conn))
                            {
                                cmdDriver.Parameters.AddWithValue("@TripID", tripId);
                                object result = cmdDriver.ExecuteScalar();
                                if (result != null) driverId = Convert.ToInt32(result);
                            }

                            if (driverId != 0)
                            {
                                using (SqlCommand cmdMsg = new SqlCommand(
                                    "INSERT INTO Messages (DriverID, TripID, MessageText) VALUES (@driverId, @tripId, @msg)", conn))
                                {
                                    cmdMsg.Parameters.AddWithValue("@driverId", driverId);
                                    cmdMsg.Parameters.AddWithValue("@tripId", tripId);
                                    cmdMsg.Parameters.AddWithValue("@msg", $"Trip from {startLoc} → {endLoc} exceeded planned distance by {deltaVsPlanned} km.");
                                    cmdMsg.ExecuteNonQuery();
                                }
                            }
                        }
                    }

                    MessageBox.Show("Final mileage saved and trip completed.");
                }
                else
                {
                    MessageBox.Show("Initial mileage saved. Trip status set to 'In Transit'.");
                }

                LoadEscortTripsAuto();
                LoadEscortRequests();// refresh trips
            }
        }



        private string GetEscortStatus(int tripID)
        {
            string status = "";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT Status FROM Escort WHERE TripID = @TripID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@TripID", tripID);
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        status = result.ToString();
                    }
                }
            }

            return status;
        }

        private void button4_Click(object sender, EventArgs e)
        {
            dgvDrivers.DataSource = null;
            dgvDrivers.Rows.Clear();
            LoadDriversWithAvailability();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            Log log = new Log(username);
            log.Show();
            this.Hide();
        }

        private void cmbTripID_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbTripID.SelectedValue == null || cmbTripID.SelectedValue is DataRowView)
                return;

            if (!int.TryParse(cmbTripID.SelectedValue.ToString(), out int tripId))
                return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // --- Get Status & Initial Mileage ---
                string status = "";
                object initialMileageObj = null;

                using (SqlCommand cmdStatus = new SqlCommand("SELECT Status FROM Escort WHERE TripID = @TripID", conn))
                {
                    cmdStatus.Parameters.AddWithValue("@TripID", tripId);
                    object statusObj = cmdStatus.ExecuteScalar();
                    status = statusObj != null ? statusObj.ToString() : "";
                }

                using (SqlCommand cmdMileage = new SqlCommand("SELECT [Initial Mileage] FROM MileageLog WHERE TripID = @TripID", conn))
                {
                    cmdMileage.Parameters.AddWithValue("@TripID", tripId);
                    initialMileageObj = cmdMileage.ExecuteScalar();
                }

                txtInitial.Text = initialMileageObj != null && initialMileageObj != DBNull.Value
                    ? initialMileageObj.ToString()
                    : "";

                // --- Set ReadOnly dynamically ---
                // Completed → cannot edit initial
                // In Transit → can edit initial only if empty (optional)
                txtInitial.ReadOnly = status == "Completed" || (status == "In Transit" && !string.IsNullOrEmpty(txtInitial.Text));

                // --- Get Start & End Locations ---
                string startLoc = "", endLoc = "";
                using (SqlCommand cmdTrip = new SqlCommand(@"
            SELECT er.StartLocation, er.EndLocation
            FROM Escort e
            INNER JOIN EscortRequest er ON e.RequestID = er.RequestID
            WHERE e.TripID = @TripID", conn))
                {
                    cmdTrip.Parameters.AddWithValue("@TripID", tripId);
                    using (SqlDataReader reader = cmdTrip.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            startLoc = reader["StartLocation"].ToString();
                            endLoc = reader["EndLocation"].ToString();
                        }
                    }
                }

                if (string.IsNullOrEmpty(startLoc) || string.IsNullOrEmpty(endLoc))
                {
                    txtCityDistance.Text = "0";
                    txtCityDistance.ReadOnly = true;
                    return;
                }

                // --- Calculate Total Planned Distance (3 segments) ---
                decimal companyToStart = 0m, startToEnd = 0m, endToCompany = 0m;

                using (SqlCommand cmdDist = new SqlCommand(@"
            SELECT DistanceToLocationKm 
            FROM CompanyToLocationDistances
            WHERE CompanyLocation = 'Pinetown, Durban' AND LocationName = @City", conn))
                {
                    cmdDist.Parameters.AddWithValue("@City", startLoc);
                    companyToStart = Convert.ToDecimal(cmdDist.ExecuteScalar() ?? 0);
                }

                using (SqlCommand cmdDist = new SqlCommand(@"
            SELECT Distance
            FROM Routes
            WHERE StartLocationID = (SELECT LocationID FROM Locations WHERE CityName = @Start)
              AND EndLocationID = (SELECT LocationID FROM Locations WHERE CityName = @End)", conn))
                {
                    cmdDist.Parameters.AddWithValue("@Start", startLoc);
                    cmdDist.Parameters.AddWithValue("@End", endLoc);
                    startToEnd = Convert.ToDecimal(cmdDist.ExecuteScalar() ?? 0);
                }

                using (SqlCommand cmdDist = new SqlCommand(@"
            SELECT DistanceFromLocationKm
            FROM CompanyToLocationDistances
            WHERE CompanyLocation = 'Pinetown, Durban' AND LocationName = @City", conn))
                {
                    cmdDist.Parameters.AddWithValue("@City", endLoc);
                    endToCompany = Convert.ToDecimal(cmdDist.ExecuteScalar() ?? 0);
                }

                decimal totalPlannedDistance = companyToStart + startToEnd + endToCompany;
                txtCityDistance.Text = totalPlannedDistance.ToString("N2");
                txtCityDistance.ReadOnly = true;
                string breakdown =
                $"Company (Pinetown, Durban) → {startLoc}: {companyToStart:N2} km\n" +
                $"{startLoc} → {endLoc}: {startToEnd:N2} km\n" +
                $"{endLoc} → Company (Pinetown, Durban): {endToCompany:N2} km\n\n" +
                $"Total: {totalPlannedDistance:N2} km";

                toolTip1.SetToolTip(txtCityDistance, breakdown);
                // --- Optional: pre-fill final mileage and total if completed ---
                if (status == "Completed")
                {
                    object finalMileageObj = null;
                    object initialMileageObjDb = null;

                    using (SqlCommand cmd = new SqlCommand("SELECT [Initial Mileage], [Final Mileage] FROM MileageLog WHERE TripID = @TripID", conn))
                    {
                        cmd.Parameters.AddWithValue("@TripID", tripId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                initialMileageObjDb = reader["Initial Mileage"];
                                finalMileageObj = reader["Final Mileage"];
                            }
                        }
                    }

                    int initial = initialMileageObjDb != null && initialMileageObjDb != DBNull.Value
                        ? Convert.ToInt32(initialMileageObjDb)
                        : 0;
                    int final = finalMileageObj != null && finalMileageObj != DBNull.Value
                        ? Convert.ToInt32(finalMileageObj)
                        : 0;

                    txtInitial.Text = initial.ToString();
                    txtFinal.Text = final.ToString();
                    txtTotalMileage.Text = (final - initial).ToString(); // show distance traveled, not final
                }
                else
                {
                    txtFinal.Text = "";
                    txtTotalMileage.Text = "";
                }
            }
        }

        private void label8_Click(object sender, EventArgs e)
        {

        }

        private void dgvDriverReplies_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvDriverReplies.CurrentRow != null)
            {
                DataRowView drv = dgvDriverReplies.CurrentRow.DataBoundItem as DataRowView;
                if (drv != null)
                {
                    string startLoc = drv["StartLocation"].ToString();
                    string endLoc = drv["EndLocation"].ToString();
                    lblTripInfo.Text = $"Trip: {startLoc} → {endLoc}";

                    txtManagerMessage.Text = drv["ManagerMessage"].ToString();
                    txtDriverReply.Text = drv["DriverReply"]?.ToString() ?? "(No reply yet)";
                }
            }

        }

        private void button6_Click(object sender, EventArgs e)
        {
            LoadMessagesAndReplies();
        }

        private void button7_Click(object sender, EventArgs e)
        {
            txtPassword.Text = GenerateStrongPassword(8);
        }
        private string GenerateStrongPassword(int length)
        {
            const string validChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890!@#$%^&*()";
            StringBuilder result = new StringBuilder();
            Random rnd = new Random();

            for (int i = 0; i < length; i++)
            {
                result.Append(validChars[rnd.Next(validChars.Length)]);
            }
            return result.ToString();
        }

        private void button8_Click(object sender, EventArgs e)
        {
            if (txtDriverName.Text.Trim() == "" || txtDriverEmail.Text.Trim() == "" ||
               txtLicense.Text.Trim() == "" || txtPhone.Text.Trim() == "" ||
               cmbGender.Text == "" || txtPassword.Text.Trim() == "")
            {
                MessageBox.Show("Please fill all fields.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validate email
            if (!Regex.IsMatch(txtDriverEmail.Text, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                MessageBox.Show("Invalid email format.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validate phone (only digits, length 7–15)
            if (!Regex.IsMatch(txtPhone.Text, @"^[0-9]{7,15}$"))
            {
                MessageBox.Show("Phone number must be digits only (7–15).", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();
                SqlTransaction transaction = con.BeginTransaction();

                try
                {
                    // Check for duplicate license number
                    string checkLicense = "SELECT COUNT(*) FROM Driver WHERE [License Number] = @license";
                    SqlCommand checkCmd = new SqlCommand(checkLicense, con, transaction);
                    checkCmd.Parameters.AddWithValue("@license", txtLicense.Text.Trim());

                    int exists = (int)checkCmd.ExecuteScalar();
                    if (exists > 0)
                    {
                        MessageBox.Show("License number already exists.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        transaction.Rollback();
                        return;
                    }

                    // Username = Driver Email
                    string username = txtDriverEmail.Text.Trim();

                    // Step 1: Insert into Users
                    string userQuery = "INSERT INTO Users (Username, Password, Position) " +
                                       "OUTPUT INSERTED.UserID VALUES (@username, @password, @position)";
                    SqlCommand userCmd = new SqlCommand(userQuery, con, transaction);
                    userCmd.Parameters.AddWithValue("@username", username);
                    userCmd.Parameters.AddWithValue("@password", txtPassword.Text.Trim());
                    userCmd.Parameters.AddWithValue("@position", "Driver");

                    int newUserId = (int)userCmd.ExecuteScalar();

                    // Step 2: Insert into Driver
                    string driverQuery = "INSERT INTO Driver ([Driver Name], [Driver Email], [License Number], [UserID], [Phone Number], [Gender]) " +
                                         "VALUES (@name, @email, @license, @userId, @phone, @gender)";
                    SqlCommand driverCmd = new SqlCommand(driverQuery, con, transaction);
                    driverCmd.Parameters.AddWithValue("@name", txtDriverName.Text.Trim());
                    driverCmd.Parameters.AddWithValue("@email", txtDriverEmail.Text.Trim());
                    driverCmd.Parameters.AddWithValue("@license", txtLicense.Text.Trim());
                    driverCmd.Parameters.AddWithValue("@userId", newUserId);
                    driverCmd.Parameters.AddWithValue("@phone", txtPhone.Text.Trim());
                    driverCmd.Parameters.AddWithValue("@gender", cmbGender.Text);

                    driverCmd.ExecuteNonQuery();

                    // Commit transaction
                    transaction.Commit();
                    MessageBox.Show("Driver and login created successfully.\n\nUsername: " + username + "\nPassword: " + txtPassword.Text,
                                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ClearFields();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("Error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private void ClearFields()
        {
            txtDriverName.Clear();
            txtDriverEmail.Clear();
            txtLicense.Clear();
            txtPhone.Clear();
            cmbGender.SelectedIndex = -1;
            txtPassword.Clear();

        }

        private void button9_Click(object sender, EventArgs e)
        {
            string plate = txtPlate.Text.Trim().ToUpper();
            string model = txtModel.Text.Trim();

            // Validate input
            if (plate == "" || model == "")
            {
                MessageBox.Show("Please enter License Plate and Model.",
                                "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // South African license plate regex
            Regex saPlateRegex = new Regex(@"^([A-Z]{2,3}\s?\d{1,6}\s?[A-Z]{0,3})$");

            if (!saPlateRegex.IsMatch(plate.Replace("-", "")))
            {
                MessageBox.Show("Invalid South African license plate format.\n\nExamples:\nABC 123 GP\nCAA 12345\nND 123456",
                                "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Vehicle Model regex
            Regex modelRegex = new Regex(@"^[A-Za-z0-9\s\-]{2,50}$");

            if (!modelRegex.IsMatch(model))
            {
                MessageBox.Show("Invalid Vehicle Model.\nOnly letters, numbers, spaces, and dashes are allowed.\nExample: Hilux 2.8 GD-6",
                                "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();
                SqlTransaction transaction = con.BeginTransaction();

                try
                {
                    // Check if plate already exists
                    string checkQuery = "SELECT COUNT(*) FROM Vehicle WHERE [Vehicle License Plate] = @plate";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, con, transaction);
                    checkCmd.Parameters.AddWithValue("@plate", plate);

                    int exists = (int)checkCmd.ExecuteScalar();
                    if (exists > 0)
                    {
                        MessageBox.Show("This license plate already exists.",
                                        "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        transaction.Rollback();
                        return;
                    }

                    // Insert vehicle
                    string query = "INSERT INTO Vehicle ([Vehicle License Plate], [Vehicle Model]) " +
                                   "VALUES (@plate, @model)";
                    SqlCommand cmd = new SqlCommand(query, con, transaction);
                    cmd.Parameters.AddWithValue("@plate", plate);
                    cmd.Parameters.AddWithValue("@model", model);
                    cmd.ExecuteNonQuery();

                    transaction.Commit();
                    MessageBox.Show("Vehicle added successfully.",
                                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ClearFields();
                    LoadVehicles();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("Error: " + ex.Message,
                                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void txtDrverName_TextChanged(object sender, EventArgs e)
        {
            LoadReport(txtDrverName.Text);
        }
    }
}
    

