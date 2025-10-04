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
using System.Runtime.InteropServices;
using System.Drawing.Printing;

namespace ESCORT_TRANSPORTATION_MANAGEMENT_SYSTEM
{

    public partial class Receptionist : Form
    {
        private readonly string username;
        private readonly string connectionString = "Data Source=146.230.177.46;Initial Catalog=WstGrp8;" +
            "User ID=WstGrp8;" +
            "Password=7gabb";
        private double distanceR;
        

        private DataRow receiptRow;
        const string sql = @"  SELECT  
    e.TripID,
    c.Name AS ClientName,
    l1.CityName AS StartLocation,
    l1.Province AS StartProvince,
    l2.CityName AS EndLocation,
    l2.Province AS EndProvince,
    e.Tax,
    e.RatePerUnit,
    e.[Total Amount]
        FROM Escort e
        JOIN Locations l1 ON e.StartLocation = l1.CityName   
    JOIN Locations l2 ON e.EndLocation = l2.CityName     
            WHERE e.TripID = @TripID;
                    ";


        private int cID;
       


        public Receptionist(string username)
        {
            InitializeComponent();
          
            this.username = username;
            LoadClientList();
            SetupPaymentMethods();
            this.cmbClientName.SelectedIndexChanged += cmbClientName_SelectedIndexChanged;
            this.button1.Click += button1_Click;
            this.printDocument1.PrintPage += printDocument1_PrintPage;
            LoadProvinces();
            cmbClients.TextUpdate += cmbClients_TextUpdate;
        }





        
        
        private void SetupPaymentMethods()
        {
            cmbPaymentMethod.Items.AddRange(new[] { "Cash", "Card", "Bank Transfer" });
            cmbPaymentMethod.SelectedIndex = 0;
            grpPaymentDetails.Visible = false;
        }

        private void Receptionist_Load(object sender, EventArgs e)
        {
            LoadClientList();
            ProfileIcon.Cursor = Cursors.Hand;
            ProfileIcon.Click += ProfileIcon_Click;
            dateTimePicker1.MinDate = DateTime.Today;
            LoadEscortRequests();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = @"
            SELECT e.RequestID AS TripID,
                   c.Name
            FROM Escort e
            JOIN EscortRequest er ON er.RequestID = e.RequestID
            JOIN Client c ON c.ClientID = er.ClientID
            WHERE er.Status = 'Completed'";
                using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                {
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    cmbClientName.DataSource = dt;
                    cmbClientName.DisplayMember = "Name";
                    cmbClientName.ValueMember = "TripID";
                }


            }
        }

        private void LoadClientList()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "Select ClientID, Name FROM Client ORDER BY ClientID DESC";
                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);



                dt.Columns["ClientID"].DataType = typeof(int);
                cmbClients.DataSource = dt;
                cmbClients.DisplayMember = "Name";
                cmbClients.ValueMember = "ClientID";
            }
        }
        public void SelectClient(int clientID)
        {
            LoadClientList();
            cmbClients.BindingContext = new BindingContext();
            cmbClients.SelectedValue = clientID;
        }

        int GetLocationID(string cityName, string province, SqlConnection conn)
            {

                string query = "SELECT LocationID FROM Locations WHERE CityName = @CityName AND Province = @Province";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CityName", cityName);
                    cmd.Parameters.AddWithValue("@Province", province);
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                        return Convert.ToInt32(result);
                    else
                        throw new Exception($"Location not found: {cityName}, {province}");
                }
            }
        decimal? GetRouteDistance(int startID, int endID, SqlConnection conn)
        {
            string query = @"
        SELECT Distance FROM Routes
        WHERE (StartLocationID = @StartID AND EndLocationID = @EndID)
           OR (StartLocationID = @EndID AND EndLocationID = @StartID)";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@StartID", startID);
                cmd.Parameters.AddWithValue("@EndID", endID);
                object result = cmd.ExecuteScalar();
                if (result != null)
                    return Convert.ToDecimal(result);
                else
                    return null; // route not found
            }
        }
        private int GetLocation(string cityName)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT LocationID FROM Locations WHERE CityName = @CityName";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CityName", cityName);
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                        return Convert.ToInt32(result);
                    else
                        throw new Exception($"City not found: {cityName}");
                }
            }
        }
        private Boolean request = false;

        private void btnRequest_Click(object sender, EventArgs e)
        {
            // --- 1. Validate inputs ---
            if (cmbClients.SelectedIndex == -1 ||
                string.IsNullOrWhiteSpace(comboBoxCity.SelectedItem?.ToString()) ||
                string.IsNullOrWhiteSpace(comboBoxCityEnd.SelectedItem?.ToString()) ||
                string.IsNullOrWhiteSpace(txtPermit.Text) ||
                string.IsNullOrWhiteSpace(txtWeight.Text) ||
                string.IsNullOrWhiteSpace(cmbGoodsType.SelectedItem?.ToString()))
            {
                MessageBox.Show("Fill all fields including selecting a client, start/end locations, goods type, weight, and permit.",
                    "Missing Info", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // --- 2. Parse weight ---
            if (!decimal.TryParse(txtWeight.Text, out decimal weight) || weight <= 0)
            {
                MessageBox.Show("Please enter a valid weight in tons.");
                return;
            }

            int clientId = Convert.ToInt32(cmbClients.SelectedValue);
            string goodsType = cmbGoodsType.SelectedItem.ToString();

            // --- 3. Calculate distance ---
            decimal? distance = null;
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                int startID = GetLocationID(comboBoxCity.SelectedItem?.ToString(), comboBoxProvince.SelectedItem?.ToString(), conn);
                int endID = GetLocationID(comboBoxCityEnd.SelectedItem?.ToString(), comboBoxProvinceEnd.SelectedItem?.ToString(), conn);

                distance = GetRouteDistance(startID, endID, conn);
                if (!distance.HasValue)
                {
                    MessageBox.Show("Route not found.");
                    return;
                }
            }

            // --- 4. Insert escort request ---
            using (SqlConnection conn = new SqlConnection(connectionString))
                 {
                     conn.Open();
                    string insertQuery = @"
                        INSERT INTO EscortRequest 
                            (ClientID, StartLocation, EndLocation, DeliveryDate, Status, Permit, [Goods Type], Weight)
                        VALUES 
                           (@ClientID, @Start, @End, @Date, 'Pending', @Permit, @GoodsType, @Weight)";
                
                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                     {
                        insertCmd.Parameters.AddWithValue("@ClientID", clientId);
                         insertCmd.Parameters.AddWithValue("@Start", comboBoxCity.SelectedItem?.ToString());
                         insertCmd.Parameters.AddWithValue("@End", comboBoxCityEnd.SelectedItem?.ToString());
                         insertCmd.Parameters.AddWithValue("@Date", dateTimePicker1.Value.Date);
                         insertCmd.Parameters.AddWithValue("@Permit", txtPermit.Text);
                         insertCmd.Parameters.AddWithValue("@GoodsType", goodsType);
                         insertCmd.Parameters.AddWithValue("@Weight", weight);
                
                        insertCmd.ExecuteNonQuery();
                     }
                 }
                request = true;

            // --- 5. Fetch the inserted request for receipt ---
            string startCity = comboBoxCity.SelectedItem?.ToString();
            string endCity = comboBoxCityEnd.SelectedItem?.ToString();
            receiptRow = GetReceiptData(clientId, startCity, endCity, dateTimePicker1.Value.Date, goodsType);

            // --- 6. Calculate total amount dynamically ---
            decimal baseRate = 50; // Fixed base rate per km (adjust if you have a goods table)
            decimal ratePerTon = 20; // Extra per ton
            decimal travelExpense = distance.Value * baseRate + distance.Value * ratePerTon * weight;
            decimal tax = travelExpense * 0.15m;
             totalAmount = travelExpense + tax;

            txtTotalAmount.Text = totalAmount.ToString("F2");

            // --- 7. Show print preview ---
            PrintPreviewDialog preview = new PrintPreviewDialog();
            preview.Document = printDocument1; // Make sure your printDocument1 uses receiptRow and totalAmount
            preview.ShowDialog();

            tabControl1.SelectedTab = tabPage3;
            MessageBox.Show("Please complete payment to confirm.",
                "Payment Required", MessageBoxButtons.OK, MessageBoxIcon.Information);

        }
        private void LoadEscortRequests()
        {
            if (cmbClients.SelectedIndex == -1) return;

            int clientId = Convert.ToInt32(cmbClients.SelectedValue);
            cID = clientId;
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string escortQuery = @"SELECT r.RequestID, c.Name AS ClientName, r.StartLocation, r.EndLocation, 
                         r.DeliveryDate, r.Status, r.Permit, r.[Goods Type]
                         FROM EscortRequest r
                         JOIN Client c ON r.ClientID = c.ClientID";
                SqlCommand escortCmd = new SqlCommand(escortQuery, conn);
                escortCmd.Parameters.AddWithValue("@ClientID", clientId);

                SqlDataAdapter adapter = new SqlDataAdapter(escortCmd);
                DataTable table = new DataTable();
                adapter.Fill(table);

                dgvEscortRequests.DataSource = table;
                dgvEscortRequests.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
                foreach (DataGridViewColumn column in dgvEscortRequests.Columns)
                {
                    column.MinimumWidth = 100;
                }
            }
        }

        private DataRow GetReceiptData(
            int clientID,
            string startCity,
            string endCity,
            DateTime deliveryDate,
                string goodsType)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string query = @"
                SELECT TOP 1 
                    e.RequestID,
                    c.Name,
                    e.[Goods Type] AS LoadType,
                    e.Weight,
                    lStart.CityName AS StartCity,
                    lStart.Province AS StartProvince,
                    lEnd.CityName AS EndCity,
                    lEnd.Province AS EndProvince,
                    r.Distance AS ActualDistance,
                    r.EstimatedTime,
                    e.DeliveryDate
                    FROM EscortRequest e
                    INNER JOIN Client c ON e.ClientID = c.ClientID
                    INNER JOIN Locations lStart ON e.StartLocation = lStart.CityName
                    INNER JOIN Locations lEnd ON e.EndLocation = lEnd.CityName
                    LEFT JOIN Routes r 
                        ON r.StartLocationID = lStart.LocationID
                       AND r.EndLocationID = lEnd.LocationID
                    WHERE e.ClientID = @ClientID
                      AND e.StartLocation = @StartCity
                      AND e.EndLocation = @EndCity
                      AND e.DeliveryDate = @DeliveryDate
                      AND e.[Goods Type] = @GoodsType
                    ORDER BY e.RequestID DESC"; // most recent matching request

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ClientID", clientID);
                    cmd.Parameters.AddWithValue("@StartCity", startCity);
                    cmd.Parameters.AddWithValue("@EndCity", endCity);
                    cmd.Parameters.AddWithValue("@DeliveryDate", deliveryDate);
                    cmd.Parameters.AddWithValue("@GoodsType", goodsType);

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        if (dt.Rows.Count > 0)
                            return dt.Rows[0];
                        else
                            throw new Exception("No matching escort request found.");
                    }
                }
            }
        }



        private void ProfileIcon_Click(object sender, EventArgs e)
        {
            var clientForm = new Client_Profile(username);
            clientForm.Owner = this;
            clientForm.ShowDialog();



            LoadClientList();
        }

        private void btnReload_Click(object sender, EventArgs e)
        {
            dgvEscortRequests.DataSource = null;
            dgvEscortRequests.Rows.Clear();
            txtSearch.Text = "";
            LoadEscortRequests();
            ClearStatusHighlights();
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            string keyword = txtSearch.Text.Trim();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string query = @"SELECT r.RequestID, c.Name AS ClientName, r.StartLocation, r.EndLocation, 
                         r.DeliveryDate, r.Status, r.Permit, r.[Goods Type]
                         FROM EscortRequest r
                         JOIN Client c ON r.ClientID = c.ClientID
                          WHERE c.Name LIKE @Keyword";

                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@Keyword", "%" + keyword + "%");

                DataTable table = new DataTable();
                adapter.Fill(table);
                dgvEscortRequests.DataSource = table;
            }

            HighlightStatusBasedOnSearch(keyword);
        }
        private void HighlightStatusBasedOnSearch(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
            {
                ClearStatusHighlights();
                return;
            }
            keyword = keyword.ToLower();

            foreach (DataGridViewRow row in dgvEscortRequests.Rows)
            {
                // Check if the row has a "Status" column
                if (row.Cells["Status"] != null && row.Cells["Status"].Value != null)
                {
                    DataGridViewCell statusCell = row.Cells["Status"];

                    // Reset background color first
                    statusCell.Style.BackColor = Color.White;

                    // If ClientName matches the search, highlight Status
                    if (row.Cells["ClientName"].Value != null &&
                        row.Cells["ClientName"].Value.ToString().ToLower().Contains(keyword))
                    {
                        statusCell.Style.BackColor = Color.Pink;  // Highlight Status
                    }
                }
            }
        }
        private void ClearStatusHighlights()
        {
            foreach (DataGridViewRow row in dgvEscortRequests.Rows)
            {
                if (row.Cells["Status"] != null)
                {
                    row.Cells["Status"].Style.BackColor = Color.White; // Reset to default
                }
            }
        }

        private void cmbPaymentMethod_SelectedIndexChanged(object sender, EventArgs e)
        {
            grpPaymentDetails.Controls.Clear();
            grpPaymentDetails.Text = $"{cmbPaymentMethod.Text} Details";
            grpPaymentDetails.Visible = true;
            switch (cmbPaymentMethod.Text)
            {
                case "Cash":
                    AddLabel("Pay cash at the office.");
                    break;
                case "Card":
                    AddCardControls();
                    break;
                case "Bank Transfer":
                    AddBankTransferControls();
                    break;
            }
        }
        private void AddLabel(string text)
        {
            var lbl = new Label { Text = text, AutoSize = true, Location = new Point(20, 20) };
            grpPaymentDetails.Controls.Add(lbl);
        }

        private void AddCardControls()
        {
            int yPos = 20;
            AddTextBoxWithPlaceholder("Card Number", "txtCardNumber", yPos); yPos += 40;
            AddTextBoxWithPlaceholder("Name on Card", "txtCardName", yPos); yPos += 40;
            AddTextBoxWithPlaceholder("Expiry (MM/YY)", "txtExpiry", yPos); yPos += 40;
            AddTextBoxWithPlaceholder("CVV", "txtCVV", yPos);
        }
        private void AddBankTransferControls()
        {
            int yPos = 20;
            AddTextBoxWithPlaceholder("Bank Name", "txtBankName", yPos); yPos += 40;
            AddTextBoxWithPlaceholder("Account Number", "txtAccountNumber", yPos); yPos += 40;
            AddTextBoxWithPlaceholder("Reference", "txtReference", yPos);
        }

        private void AddTextBoxWithPlaceholder(string placeholder, string name, int yPos)
        {
            var txt = new TextBox
            {
                Name = name,
                Location = new Point(20, yPos),
                Width = 250
            };
            txt.SetPlaceholder(placeholder);
            grpPaymentDetails.Controls.Add(txt);
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
           
            cmbClients.SelectedIndex = -1;
            cmbGoodsType.SelectedIndex = -1;
            cmbPaymentMethod.SelectedIndex = -1;
            comboBoxCity.SelectedIndex = -1;
            comboBoxCityEnd.SelectedIndex = -1;
            comboBoxProvince.SelectedIndex = 0;
            comboBoxProvinceEnd.SelectedIndex = -0;
            txtWeight.Text = "";
            dateTimePicker1.Value = DateTime.Today;
            txtPermit.Text = "";
            cmbGoodsType.SelectedItem = "";

        }

        private void btnLogOut_Click(object sender, EventArgs e)
        {
            Log log = new Log(username);
            log.Show();
            this.Hide();
        }

        private void cmbClientName_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbClientName.SelectedValue is int tripId)
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT [Total Amount] FROM Escort WHERE RequestID = @TripID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TripID", tripId);
                        object result = cmd.ExecuteScalar();
                        txtTotalAmount.Text = (result != null && result != DBNull.Value)
                            ? ((decimal)result).ToString("F2")
                            : "0.00";
                    }
                }
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {

            if (!request)
            {
                MessageBox.Show("Please request a trip first.");
                return;
            }

            //  Validate client selection
            if (cmbClientName.SelectedIndex < 0)
            {
                MessageBox.Show("Select a client.");
                return;
            }

            //  Validate payment method
            string method = cmbPaymentMethod.SelectedIndex >= 0 ? cmbPaymentMethod.Text : string.Empty;
            if (!ValidatePaymentMethod(method))
                return;

            //  Validate payment amount
            if (!decimal.TryParse(txtTotalAmount.Text, out decimal amount))
            {
                MessageBox.Show("Invalid amount.");
                return;
            }

            int tripId = (int)cmbClientName.SelectedValue;

            //  Check if payment already exists
            using (SqlConnection checkConn = new SqlConnection(connectionString))
            using (SqlCommand checkCmd = new SqlCommand(
                "SELECT COUNT(1) FROM Payment WHERE TripID = @TripID", checkConn))
            {
                checkCmd.Parameters.AddWithValue("@TripID", tripId);
                checkConn.Open();
                int existing = (int)checkCmd.ExecuteScalar();
                if (existing > 0)
                {
                    MessageBox.Show("A payment has already been made for this trip.");
                    return;
                }
            }


            //  Insert payment record (linked to tripId)
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string insertQuery = @"INSERT INTO Payment (TripID, Amount, [Payment Date],[Payment Status])
                               VALUES (@TripID, @Amount, GETDATE(), @Status)";
                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@TripID", tripId);
                    cmd.Parameters.AddWithValue("@Amount", amount);
                    cmd.Parameters.AddWithValue("@Status", 1); // 1 = Completed / Paid
                    cmd.ExecuteNonQuery();
                }
            }

            MessageBox.Show("Payment completed successfully! " +
                "Your escort request has been submitted sucessfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            request = false;

        }
        private bool ValidatePaymentMethod(string paymentMethod)
        {
            if (paymentMethod == "Card")
            {
                var txtCardNumber = grpPaymentDetails.Controls.Find("txtCardNumber", true).FirstOrDefault() as TextBox;
                if (string.IsNullOrEmpty(txtCardNumber?.Text) || txtCardNumber.Text.Length < 16)
                {
                    MessageBox.Show("Please enter a valid 16-digit card number.");
                    return false;
                }
            }
            else if (paymentMethod == "Bank Transfer")
            {
                var txtAccountNumber = grpPaymentDetails.Controls.Find("txtAccountNumber", true).FirstOrDefault() as TextBox;
                if (string.IsNullOrEmpty(txtAccountNumber?.Text) || txtAccountNumber.Text.Length < 8)
                {
                    MessageBox.Show("Please enter a valid account number.");
                    return false;
                }
            }
            return true;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (!request)
            {
                MessageBox.Show("Please request a trip");

            }
            else
            {
                receiptRow = GetReceiptData(
                    cID,
                    comboBoxCity.SelectedValue?.ToString(),
                    comboBoxCityEnd.SelectedValue?.ToString(),
                    dateTimePicker1.Value.Date,
                    cmbGoodsType.SelectedItem?.ToString()
                );

                // 🔹 Reassign totalAmount to textbox so it doesn’t disappear
                txtTotalAmount.Text = totalAmount.ToString("F2");

                PrintPreviewDialog preview = new PrintPreviewDialog();
                preview.Document = printDocument1;
                preview.ShowDialog();
            }
        }
        // Fetch goods rate details from GoodsRates table 
        private DataRow GetGoodsRate(string goodsType)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT TOP 1 * FROM GoodsRates WHERE GoodsType = @GoodsType";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@GoodsType", goodsType);
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        if (dt.Rows.Count > 0)
                            return dt.Rows[0];
                        else
                            throw new Exception($"No rate found for goods type: {goodsType}");
                    }
                }
            }
        }
        // Recipt printing :payment need to happen first
        private decimal totalAmount;
        private void printDocument1_PrintPage(object sender, PrintPageEventArgs e)
        {
            var g = e.Graphics;
            int y = 20;
            float pageWidth = e.PageBounds.Width;

            // Heading
            string heading = "**** RECEIPT ****";
            Font headingFont = new Font("Arial", 40, FontStyle.Bold);
            SizeF headingSize = g.MeasureString(heading, headingFont);
            float headingX = (pageWidth - headingSize.Width) / 2;
            g.DrawString(heading, headingFont, Brushes.Black, headingX, y);
            y += (int)headingSize.Height + 40;

            int lineSpacing = 50;
            Font bodyFont = new Font("Arial", 14);
            Font totalFont = new Font("Arial", 14, FontStyle.Bold);

            // Client info
            g.DrawString($"Client: {receiptRow["Name"]}", bodyFont, Brushes.Black, 20, y);
            y += lineSpacing;

            g.DrawString($"Trip ID: {receiptRow["RequestID"]}", bodyFont, Brushes.Black, 20, y);
            y += lineSpacing;

            // Start & End Locations
            string startCity = receiptRow["StartCity"].ToString();
            string startProvince = receiptRow["StartProvince"].ToString();
            string endCity = receiptRow["EndCity"].ToString();
            string endProvince = receiptRow["EndProvince"].ToString();
            g.DrawString($"Start Location: {startCity}, {startProvince}", bodyFont, Brushes.Black, 20, y);
            y += lineSpacing;
            g.DrawString($"End Location: {endCity}, {endProvince}", bodyFont, Brushes.Black, 20, y);
            y += lineSpacing;

            // Goods Type and Weight
            string loadType = cmbGoodsType.SelectedItem?.ToString();
            decimal weight = receiptRow["Weight"] != DBNull.Value ? Convert.ToDecimal(receiptRow["Weight"]) : 0;
            g.DrawString($"Load Type: {loadType}", bodyFont, Brushes.Black, 20, y);
            y += lineSpacing;
            g.DrawString($"Weight: {weight} tons", bodyFont, Brushes.Black, 20, y);
            y += lineSpacing;

            // Fetch distance from Routes table
            decimal distance = 0;
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                int startID = GetLocationID(startCity, startProvince, conn);
                int endID = GetLocationID(endCity, endProvince, conn);

                decimal? routeDistance = GetRouteDistance(startID, endID, conn);
                distance = routeDistance ?? 0;
            }

            // Fetch rates from GoodsRates table
            DataRow rateRow = GetGoodsRate(loadType);
            decimal baseRate = Convert.ToDecimal(rateRow["BaseRatePerKm"]);
            decimal ratePerTon = Convert.ToDecimal(rateRow["RatePerTon"]);
            decimal minCharge = Convert.ToDecimal(rateRow["MinimumCharge"]);

            // Calculate travel expense
            decimal travelExpense = distance * baseRate + distance * ratePerTon * weight;
            if (travelExpense < minCharge) travelExpense = minCharge;

            // Tax and total
            decimal taxRate = 0.15m;
            decimal tax = travelExpense * taxRate;
            decimal totalAmount = travelExpense + tax;

            // Draw financial info
            g.DrawString($"Distance: {distance} km", bodyFont, Brushes.Black, 20, y); y += lineSpacing;
            g.DrawString($"Rate: R{baseRate:N2} per km", bodyFont, Brushes.Black, 20, y); y += lineSpacing;
            g.DrawString($"Rate per Ton: R{ratePerTon:N2} per ton/km", bodyFont, Brushes.Black, 20, y); y += lineSpacing;
            g.DrawString($"Travel Expense: R{travelExpense:N2}", bodyFont, Brushes.Black, 20, y); y += lineSpacing;
            g.DrawString($"Tax (15%): R{tax:N2}", bodyFont, Brushes.Black, 20, y); y += lineSpacing;
            g.DrawString($"Total Amount: R{totalAmount:N2}", totalFont, Brushes.Black, 20, y);

            // Update total textbox
            txtTotalAmount.Text = totalAmount.ToString("F2");
            DataTable clientTable = new DataTable();
            clientTable.Columns.Add("TripID", typeof(int));
            clientTable.Columns.Add("Name", typeof(string));

            clientTable.Rows.Add(receiptRow["RequestID"], receiptRow["Name"]);

            cmbClientName.DataSource = clientTable;
            cmbClientName.DisplayMember = "Name";
            cmbClientName.ValueMember = "TripID";
            cmbClientName.SelectedIndex = 0;
        }

        private void txtStartLocation_TextChanged(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }
        // Method to load provinces into the combo box on form load
        private void LoadProvinces()
        {
            string query = "SELECT DISTINCT Province FROM Locations ORDER BY Province";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(query, conn);
                SqlDataReader reader = cmd.ExecuteReader();

                List<string> provinces = new List<string>();
                while (reader.Read())
                {
                    provinces.Add(reader.GetString(0));
                }
                comboBoxProvince.DataSource = provinces;
            }

            comboBoxCity.Enabled = false;
        }


        //  province selection change and loading cities
        private void comboBoxProvince_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            string selectedProvince = comboBoxProvince.SelectedItem.ToString();
            string query = "SELECT CityName FROM Locations WHERE Province = @Province ORDER BY CityName";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Province", selectedProvince);

                SqlDataReader reader = cmd.ExecuteReader();
                List<string> cities = new List<string>();
                while (reader.Read())
                {
                    cities.Add(reader.GetString(0));
                }

                comboBoxCity.DataSource = cities;
                comboBoxCity.Enabled = cities.Count > 0;
            }
            }

        private void LoadEndProvinces(string startCity)
        {
            string query = @"
        SELECT Province
        FROM Locations
        GROUP BY Province
        HAVING NOT (
            COUNT(CityName) = 1 AND MAX(CityName) = @StartCity
        )
        ORDER BY Province
    ";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@StartCity", startCity);

                SqlDataReader reader = cmd.ExecuteReader();

                List<string> provinces = new List<string>();
                while (reader.Read())
                    provinces.Add(reader.GetString(0));

                comboBoxProvinceEnd.DataSource = provinces;
            }
        }

        private void comboBoxProvinceEnd_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxProvinceEnd.SelectedItem == null || comboBoxCity.SelectedItem == null)
                return;

            string endProvince = comboBoxProvinceEnd.SelectedItem.ToString();
            string startCity = comboBoxCity.SelectedItem.ToString();

            string query = @"
        SELECT CityName 
        FROM Locations 
        WHERE Province = @Province AND CityName <> @StartCity 
        ORDER BY CityName
    ";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Province", endProvince);
                cmd.Parameters.AddWithValue("@StartCity", startCity);

                SqlDataReader reader = cmd.ExecuteReader();

                List<string> cities = new List<string>();
                while (reader.Read())
                    cities.Add(reader.GetString(0));

                comboBoxCityEnd.DataSource = cities;
                comboBoxCityEnd.Enabled = cities.Count > 0;
            }
        }

        private void comboBoxCity_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxCity.SelectedItem == null) return;

            string startCity = comboBoxCity.SelectedItem.ToString();

            LoadEndProvinces(startCity);

            comboBoxCityEnd.DataSource = null;
            comboBoxCityEnd.Enabled = false;
        }
        private void cmbClients_TextUpdate(object sender, EventArgs e)
        {

            string searchText = cmbClients.Text;

            if (string.IsNullOrEmpty(searchText))
            {
                cmbClients.DroppedDown = false;
                return;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT ClientID, Name FROM Client WHERE Name LIKE @search + '%'";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@search", searchText);

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        if (dt.Rows.Count > 0)
                        {
                            // Temporarily store current text
                            string currentText = cmbClients.Text;

                            cmbClients.DataSource = null;       // Clear previous binding
                            cmbClients.DataSource = dt;          // Bind new data
                            cmbClients.DisplayMember = "Name";
                            cmbClients.ValueMember = "ClientID";

                            cmbClients.DroppedDown = true;      // Show dropdown
                            cmbClients.Text = currentText;      // Keep typed text
                            cmbClients.SelectionStart = currentText.Length;
                            cmbClients.SelectionLength = 0;     // Do NOT auto-select first item
                        }
                        else
                        {
                            cmbClients.DroppedDown = false;
                        }
                    }
                }
            }
        }


        private void txtPermit_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
    public static class TextBoxExtensions
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern Int32 SendMessage(IntPtr hWnd, int msg, int wParam, [MarshalAs(UnmanagedType.LPWStr)] string lParam);

        public static void SetPlaceholder(this TextBox textBox, string placeholder)
        {
            SendMessage(textBox.Handle, EM_SETCUEBANNER, 0, placeholder);
        }
    }

