using ISTN3AS.Helpers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;


namespace ESCORT_TRANSPORTATION_MANAGEMENT_SYSTEM
{
    public partial class Driver : Form
    {
        //private string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;User ID=WstGrp8;Password=7gabb";
        public Driver()
        {
            InitializeComponent();

            LoadDriverDetails();
            LoadCompletedTrips();
            LoadUpcomingTrips();
        }

        private int currentDriverId = 0;
        private string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;User ID=WstGrp8;Password=7gabb";
        private bool DriverProfileExists(string email)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "SELECT COUNT(*) FROM Driver WHERE [Driver Email] = @Email";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Email", email);

                conn.Open();
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }
        private void DriverHomePage_Load(object sender, EventArgs e)
        {
            if (!DriverProfileExists(Session.Username))
            {
                MessageBox.Show("Please complete your profile before using the system.", "Profile Incomplete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ProfilePage profile = new ProfilePage(this);
                profile.Show();
                this.Hide();
                return;
            }

            currentDriverId = Session.DriverID; // directly use the session variable
            LoadDriverMessages(currentDriverId);
            LoadDriverDetails();

        }

        private int GetDriverIdByEmail(string email)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT DriverID FROM Driver WHERE [Driver Email] = @Email", conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    object result = cmd.ExecuteScalar();
                    return (result != null) ? Convert.ToInt32(result) : 0;
                }
            }
        }

        private void LoadDriverMessages(int driverId)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = @"
                  SELECT 
                        m.MessageID,
                        m.DriverID,
                        m.TripID,
                        m.MessageText,
                        er.StartLocation,
                        er.EndLocation,
                        m.SentDate
                    FROM Messages m
                    INNER JOIN Escort e ON m.TripID = e.TripID
                    INNER JOIN EscortRequest er ON e.RequestID = er.RequestID
                    LEFT JOIN Replies r ON m.MessageID = r.MessageID
                    WHERE m.DriverID = @DriverID
                      AND r.ReplyID IS NULL
                    ORDER BY m.SentDate DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@DriverID", driverId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvMessages.DataSource = dt;

                    // Hide IDs
                    if (dgvMessages.Columns["MessageID"] != null)
                        dgvMessages.Columns["MessageID"].Visible = false;
                    if (dgvMessages.Columns["TripID"] != null)
                        dgvMessages.Columns["TripID"].Visible = false;
                }
            }
        }

        private void LoadDriverDetails()
        {
            string driverEmail = Session.Username;
            string driverName = "";

            // Get driver name and UserID
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string query1 = "SELECT [Driver Name], UserID FROM Driver WHERE [Driver Email] = @Email";
                using (SqlCommand cmd = new SqlCommand(query1, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", driverEmail);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            driverName = reader["Driver Name"].ToString();
                            Session.UserID = Convert.ToInt32(reader["UserID"]);
                            lblWelcome.Text = $"Welcome, {driverName}!";
                        }
                        else
                        {
                            lblWelcome.Text = "New user, please update profile.";
                            return;
                        }
                    }
                }
            }

            // Get closest trip
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query1 = @"
SELECT TOP 1
    ER.StartLocation + ' to ' + ER.EndLocation AS TripTitle,
    V.[Vehicle Model]
FROM 
    EscortRequest ER
INNER JOIN 
    Driver D ON ER.DriverID = D.DriverID
INNER JOIN 
    Vehicle V ON ER.VehicleID = V.VehicleID
WHERE 
    D.UserID = @UserID
    AND ER.Status in ('Approved', 'In Transit')
ORDER BY 
    ABS(DATEDIFF(day, GETDATE(), ER.DeliveryDate)) ASC";

                using (SqlCommand cmd = new SqlCommand(query1, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", Session.UserID);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string tripTitle = reader["TripTitle"].ToString();
                            string vehicleModel = reader["Vehicle Model"].ToString();

                            lblTitle.Text = tripTitle;
                            lblAss.Text = $"{vehicleModel}";
                        }
                        else
                        {
                            lblTitle.Text = "No approved trips assigned.";
                            lblAss.Text = "No vehicle assigned.";
                        }
                    }
                }

            }

            string info = @"
SELECT TOP 1
    ER.StartLocation,
    ER.EndLocation,
    V.[Vehicle Model],
    V.[Vehicle License Plate]
FROM 
    EscortRequest ER
INNER JOIN 
    Driver D ON ER.DriverID = D.DriverID
INNER JOIN 
    Vehicle V ON ER.VehicleID = V.VehicleID
WHERE 
    D.UserID = @UserID
    AND ER.Status IN ('Approved', 'In Transit')
ORDER BY 
    ABS(DATEDIFF(day, GETDATE(), ER.DeliveryDate)) ASC";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(info, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", Session.UserID);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            lblStartLocation.Text = $"{reader["StartLocation"]}";
                            lblEndLocation.Text = $"{reader["EndLocation"]}";
                            lblModel.Text = $"{reader["Vehicle Model"]}";
                            lblPlate.Text = $"{reader["Vehicle License Plate"]}";
                        }
                        else
                        {
                            lblStartLocation.Text = "No approved trip found.";
                            lblEndLocation.Text = "";
                            lblModel.Text = "N/A";
                            lblPlate.Text = "N/A";
                        }
                    }
                }
            }
        }



        private void LoadUpcomingTrips()
        {
            string query = @"
        SELECT E.[Start Location], E.[End Location], E.Delivery_Date, E.Status
        FROM Escort E
        INNER JOIN Driver D ON E.DriverID = D.DriverID
        WHERE D.UserID = @UserID AND E.Status = 'Approved'
        ORDER BY E.Delivery_Date DESC";

            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UserID", Session.UserID);
                new SqlDataAdapter(cmd).Fill(dt);
            }

            if (dt.Rows.Count == 0)
            {

                var emptyRow = dt.NewRow();
                emptyRow["Start Location"] = "No upcoming trips";
                dt.Rows.Add(emptyRow);
            }

            dgvUpcoming.DataSource = dt;
        }




        private void LoadCompletedTrips()
        {
            string query = @"
        SELECT 

            E.[Start Location], 
            E.[End Location], 
            E.Delivery_Date, 
            E.Status
        FROM Escort E
        INNER JOIN Driver D 
            ON E.DriverID = D.DriverID
        WHERE D.UserID = @UserID 
          AND E.Status = 'Completed'
        ORDER BY E.Delivery_Date DESC";

            // Fill the DataTable
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UserID", Session.UserID);
                new SqlDataAdapter(cmd).Fill(dt);
            }

            // If no rows, add a placeholder row just like LoadUpcomingTrips()
            if (dt.Rows.Count == 0)
            {
                var emptyRow = dt.NewRow();
                emptyRow["Start Location"] = "No completed trips";
                // leave the other columns blank/null
                dt.Rows.Add(emptyRow);
            }

            // Bind to your grid
            dvPast.DataSource = dt;

        }




        private void pictureBox1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            // open profile page 
            ProfilePage pro = new ProfilePage(this);
            pro.Show();
            this.Hide();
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
        public void loadPictures()
        {
            // wishful thinking
        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void tabPage4_Click(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            Query que = new Query(this, lblModel.Text.Trim(), lblPlate.Text.Trim());
            que.Show();
            this.Hide();


        }
        private void lblTitle_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void tabPage1_Click(object sender, EventArgs e)
        {

        }

        private void lblAss_Click(object sender, EventArgs e)
        {

        }

        private void Driver_Load(object sender, EventArgs e)
        {
            // TODO: This line of code loads data into the 'wstGrp8DataSet1.Messages' table. You can move, or remove it, as needed.
            this.messagesTableAdapter.Fill(this.wstGrp8DataSet1.Messages);
            //N/A

        }

        private void tabPage5_Click(object sender, EventArgs e)
        {

        }

        private void pbVehicle_Click(object sender, EventArgs e)
        {


        }

        private void button3_Click(object sender, EventArgs e)
        {
            this.Close();
            Log log = new Log(Session.Username);
            log.Show();


        }

        private void btnAdd_Click(object sender, EventArgs e)
        {


            string connectionString = "Data Source = 146.230.177.46; " +
           "Initial Catalog = WstGrp8; User ID = WstGrp8; Password=7gabb";
            int driverId = 0;

            string pauseLocation = txtLocation.Text;
            string logDetails = txtActivity.Text;
            //DateTime timeStamp = DateTime.UtcNow();
            string typeOfFault = cbFault.SelectedItem?.ToString();

            if (string.IsNullOrWhiteSpace(pauseLocation) ||
                string.IsNullOrWhiteSpace(logDetails) ||
                string.IsNullOrWhiteSpace(typeOfFault))
            {
                MessageBox.Show("Please fill in all fields.", "Validation Error");
                return;
            }
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                //Get the TripID for this driver's ongoing trip
                int tripId = -1;
                string getTripIdQuery = "SELECT TOP 1 TripID FROM Escort WHERE DriverID = @DriverID AND Status IN ('Approved', 'In Transit')";

                using (SqlCommand cmdTrip = new SqlCommand(getTripIdQuery, conn))
                {
                    cmdTrip.Parameters.AddWithValue("@DriverID", driverId);
                    object result = cmdTrip.ExecuteScalar();

                    if (result != null && int.TryParse(result.ToString(), out tripId))
                    {
                        // Insert into EscortActivitiesLog
                        string insertQuery = @"
                    INSERT INTO EscortActivitiesLog (TripID, PauseLocation, LogDetails, TimeStamp, TypeOfFault)
                    VALUES (@TripID, @PauseLocation, @LogDetails, @TimeStamp, @TypeOfFault)";

                        using (SqlCommand cmdInsert = new SqlCommand(insertQuery, conn))
                        {
                            cmdInsert.Parameters.AddWithValue("@TripID", tripId);
                            cmdInsert.Parameters.AddWithValue("@PauseLocation", pauseLocation);
                            cmdInsert.Parameters.AddWithValue("@LogDetails", logDetails);
                            cmdInsert.Parameters.AddWithValue("@TimeStamp", DateTime.Now);
                            cmdInsert.Parameters.AddWithValue("@TypeOfFault", typeOfFault);

                            int rowsInserted = cmdInsert.ExecuteNonQuery();
                            MessageBox.Show(rowsInserted > 0 ? "Log saved successfully." : "Failed to insert log.");
                        }
                    }
                    else
                    {
                        MessageBox.Show("No ongoing trip found for this driver.");
                    }
                }
            }
        }


        private void button2_Click(object sender, EventArgs e)
        {


        }

        private void map_Click(object sender, EventArgs e)
        {

        }
        private int GetDriverID()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "SELECT DriverID FROM Driver WHERE [Driver Email] = @Email";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Email", Session.Username);

                conn.Open();
                object result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : -1;
            }
        }

        private int GetCurrentTripID()
        {
            int driverID = GetDriverID();
            if (driverID == -1)
                return -1;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"SELECT TripID 
                         FROM Escort 
                         WHERE DriverID = @DriverID AND  Status IN ('In Transit', 'Approved')";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@DriverID", driverID);

                conn.Open();
                object result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : -1;
            }
        }

        public void LoadCalender()
        {
            int driverID = GetDriverID();
            monthCalendar2.RemoveAllBoldedDates();

            DateTime today = DateTime.Today;
            List<DateTime> pastDates = new List<DateTime>();
            List<DateTime> currentDates = new List<DateTime>();
            List<DateTime> futureDates = new List<DateTime>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = @"SELECT DISTINCT [Delivery Date]
                         FROM Escort
                         WHERE DriverID = @DriverID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@DriverID", driverID);
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["Delivery Date"] != DBNull.Value)
                            {
                                DateTime deliveryDate = Convert.ToDateTime(reader["Delivery Date"]).Date;

                                if (deliveryDate < today)
                                    pastDates.Add(deliveryDate);
                                else if (deliveryDate == today)
                                    currentDates.Add(deliveryDate);
                                else
                                    futureDates.Add(deliveryDate);
                            }
                        }
                    }

                }

                // Add bolded dates
                foreach (var d in pastDates.Concat(currentDates).Concat(futureDates))
                {
                    monthCalendar2.AddBoldedDate(d);
                }

                monthCalendar2.UpdateBoldedDates();


            }

        }
        private int GetDriverIDFromEmail(string email)
        {
            int driverID = -1;
            string connectionString = "Data Source = 146.230.177.46; " +
           "Initial Catalog = WstGrp8; User ID = WstGrp8; Password=7gabb";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT DriverID FROM Driver WHERE [Driver Email] = @Email";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    object result = cmd.ExecuteScalar();

                    if (result != null)
                    {
                        driverID = Convert.ToInt32(result);
                    }
                }
            }

            return driverID;
        }


        private void btnStart_Click(object sender, EventArgs e)
        {
            string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;User ID=WstGrp8;Password=7gabb";
            int driverId = Session.DriverID;// Set to the logged-in driver's ID

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Get the ongoing trip for this driver
                int tripId = -1;
                string getTripQuery = @"
            SELECT TOP 1 TripID 
            FROM Escort 
            WHERE DriverID = @DriverID 
              AND Status ='In Transit'";

                using (SqlCommand cmd = new SqlCommand(getTripQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@DriverID", driverId);
                    object result = cmd.ExecuteScalar();

                    if (result != null && int.TryParse(result.ToString(), out tripId))
                    {
                        // --- Update Escort table ---
                        string updateEscortQuery = @"
                        UPDATE Escort 
                        SET Status = 'Completed' 
                        WHERE TripID = @TripID";
                        using (SqlCommand cmdUpdateEscort = new SqlCommand(updateEscortQuery, conn))
                        {
                            cmdUpdateEscort.Parameters.AddWithValue("@TripID", tripId);
                            cmdUpdateEscort.ExecuteNonQuery();
                        }

                        // --- Update EscortRequest table ---
                        string updateRequestQuery = @"
                        UPDATE EscortRequest
                        SET Status = 'Completed'
                        WHERE RequestID = (SELECT RequestID FROM Escort WHERE TripID = @TripID)";
                        using (SqlCommand cmdUpdateRequest = new SqlCommand(updateRequestQuery, conn))
                        {
                            cmdUpdateRequest.Parameters.AddWithValue("@TripID", tripId);
                            int rowsUpdated = cmdUpdateRequest.ExecuteNonQuery();

                            if (rowsUpdated > 0)
                                MessageBox.Show("Trip marked as completed by driver. Manager can now enter final mileage.");
                            else
                                MessageBox.Show("Failed to mark trip as completed.");
                        }
                    }
                    else
                    {
                        MessageBox.Show("No ongoing trip found for this driver.");
                    }
                }
            }

        }

        private void btnStop_Click(object sender, EventArgs e)
        {

            int driverID = GetDriverID();
            string connectionString = "Data Source = 146.230.177.46; " +
           "Initial Catalog = WstGrp8; User ID = WstGrp8; Password=7gabb";

            int tripID = -1;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();

                // Get TripID again
                string getTripQuery = @"SELECT TripID FROM Escort WHERE DriverID = @DriverID AND Status IN ('Approved','In Transit')";
                using (SqlCommand cmd = new SqlCommand(getTripQuery, con))
                {
                    cmd.Parameters.AddWithValue("@DriverID", driverID);
                    object result = cmd.ExecuteScalar();

                    if (result != null)
                    {
                        tripID = Convert.ToInt32(result);
                    }
                    else
                    {
                        MessageBox.Show("No ongoing trip found for this driver.");
                        return;
                    }
                }

                // Update StopTime
                string updateQuery = "UPDATE MileageLog SET [End Time] = @StopTime WHERE TripID = @TripID";
                using (SqlCommand updateCmd = new SqlCommand(updateQuery, con))
                {
                    updateCmd.Parameters.AddWithValue("@TripID", tripID);
                    updateCmd.Parameters.AddWithValue("@StopTime", DateTime.Now);
                    int rows = updateCmd.ExecuteNonQuery();

                    if (rows > 0)
                    {
                        MessageBox.Show("Stop time recorded.");
                    }
                    else
                    {
                        MessageBox.Show("No start time found. Please click 'Start' first.");
                    }
                }
            }
        }

        private void btnSub_Click(object sender, EventArgs e)
        {
            string email = Session.Username;
            int driverID = GetDriverIDFromEmail(email);

            if (driverID == -1)
            {
                MessageBox.Show("Driver not found.");
                return;
            }

            if (!double.TryParse(txtSpeed.Text.Trim(), out double speed) || speed < 0)
            {
                MessageBox.Show("Please enter a valid positive speed.");
                return;
            }

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();

                // Get the current TripID for the ongoing trip
                int tripID = -1;
                string getTripQuery = @"SELECT TripID FROM Escort WHERE DriverID = @DriverID AND Status IN ('Approved', 'In Transit')";

                using (SqlCommand cmd = new SqlCommand(getTripQuery, con))
                {
                    cmd.Parameters.AddWithValue("@DriverID", driverID);
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        tripID = Convert.ToInt32(result);
                    }
                    else
                    {
                        MessageBox.Show("No ongoing trip found.");
                        return;
                    }
                }

                // Check if speed is already set for this trip
                string checkSpeedQuery = "SELECT Speed FROM MileageLog WHERE TripID = @TripID";
                using (SqlCommand cmdCheck = new SqlCommand(checkSpeedQuery, con))
                {
                    cmdCheck.Parameters.AddWithValue("@TripID", tripID);
                    object speedResult = cmdCheck.ExecuteScalar();

                    if (speedResult != null && speedResult != DBNull.Value)
                    {
                        MessageBox.Show("Speed has already been recorded for this trip.");
                        return;
                    }
                }

                // Update speed if not already set
                string updateSpeedQuery = "UPDATE MileageLog SET Speed = @Speed WHERE TripID = @TripID";
                using (SqlCommand cmdUpdate = new SqlCommand(updateSpeedQuery, con))
                {
                    cmdUpdate.Parameters.AddWithValue("@Speed", speed);
                    cmdUpdate.Parameters.AddWithValue("@TripID", tripID);

                    int rowsAffected = cmdUpdate.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("Speed updated successfully.");
                        txtSpeed.Clear();
                    }
                    else
                    {
                        MessageBox.Show("Failed to update speed. Make sure a MileageLog entry exists for this trip.");
                    }
                }
            }
        }

        private void tabPage3_Click(object sender, EventArgs e)
        {

        }

        private void monthCalendar2_DateChanged(object sender, DateRangeEventArgs e)
        {

        }

        private void fillToolStripButton_Click(object sender, EventArgs e)
        {
            try
            {
                this.escortTableAdapter.Fill(this.wstGrp8DataSet.Escort);
            }
            catch (System.Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.Message);
            }

        }

        private void fillByToolStripButton_Click(object sender, EventArgs e)
        {
            try
            {
                this.escortTableAdapter.FillBy(this.wstGrp8DataSet.Escort);
            }
            catch (System.Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.Message);
            }

        }

        private void dgvMessages_SelectionChanged(object sender, EventArgs e)
        {

            if (dgvMessages.CurrentRow != null)
            {
                var row = dgvMessages.CurrentRow;

                // Use index if column names may differ
                string startLoc = row.Cells[2].Value?.ToString() ?? "Unknown"; // 3rd column (From)
                string endLoc = row.Cells[3].Value?.ToString() ?? "Unknown"; // 4th column (To)

                lblSelectedTrip.Text = $"Trip: {startLoc} → {endLoc}";
            }

        }
        private void btnSendResponse_Click(object sender, EventArgs e)
        {
            if (dgvMessages.CurrentRow == null)
            {
                MessageBox.Show("Please select a message to respond to.");
                return;
            }

            int messageId = Convert.ToInt32(dgvMessages.CurrentRow.Cells[0].Value);

            string responseText = txtResponse.Text.Trim();
            if (string.IsNullOrWhiteSpace(responseText))
            {
                MessageBox.Show("Response cannot be empty.");
                return;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                

                // Check if this driver has already replied
                string checkReplyQuery = @"
            SELECT COUNT(*) 
            FROM Replies 
            WHERE MessageID = @MessageID 
              AND DriverID = @DriverID";
                using (SqlCommand cmd = new SqlCommand(checkReplyQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@MessageID", messageId);
                    cmd.Parameters.AddWithValue("@DriverID", currentDriverId);
                    int replied = (int)cmd.ExecuteScalar();
                    if (replied > 0)
                    {
                        MessageBox.Show("You have already replied to this message.");
                        return;
                    }
                }

                // Insert reply
                string insertQuery = @"
            INSERT INTO Replies (MessageID, DriverID, ReplyText, SentDate)
            VALUES (@MessageID, @DriverID, @ReplyText, @SentDate)";
                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@MessageID", messageId);
                    cmd.Parameters.AddWithValue("@DriverID", currentDriverId);
                    cmd.Parameters.AddWithValue("@ReplyText", responseText);
                    cmd.Parameters.AddWithValue("@SentDate", DateTime.Now);
                    cmd.ExecuteNonQuery();
                }
            }

            MessageBox.Show("Reply sent successfully.");

            
            LoadDriverMessages(currentDriverId);
            txtResponse.Clear();
        }

        private void txtSpeed_TextChanged(object sender, EventArgs e)
        {

        }
    }   
    
}
    


