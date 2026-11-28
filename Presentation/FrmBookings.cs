/*Semester Project - Group 12
 * 
 * -----------------Members--------------------------
 * Dichaba Mofokeng, MFKDIC001
 * Simon Baraka, LMDSIM001 
 * Rearabilwe Kgokong, KGKREA001  
 * Khumiso Motata, MTTKAG001 
 */

using Phumla_Kamnandi_GRP_12.Properties;
using Phumla_Kamnandi_GRP_12.Business.Entities;
using Phumla_Kamnandi_GRP_12.Business.Enums;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using System.Drawing;

namespace Phumla_Kamnandi_GRP_12.Presentation
{
    public partial class FrmBookings : Form
    {
        private readonly string connectionString = Settings.Default.PhumlaKamnandiDBConnectionString;
        private ServiceLocator _services;
        private bool isInMakeBookingMode = false;
        private bool isInUpdateMode = false;
        private string selectedBookingRef = null;

        public FrmBookings()
        {
            InitializeComponent();
            _services = ServiceLocator.Instance;

            HideAllInputFields();

          
            LoadBookingsGrid();
        }
        private void FrmBookings_Load(object sender, EventArgs e)
        {
           
            checkindp.MinDate = DateTime.Today;
            checkoutdp.MinDate = DateTime.Today.AddDays(1);
        }

        private void LoadBookingsGrid()
        {
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    string query = @"
                SELECT 
                    b.BookingReference,
                    b.GuestId,
                    g.FirstName + ' ' + g.LastName AS GuestName,
                    g.Email AS GuestEmail,
                    b.CheckInDate,
                    b.CheckOutDate,
                    b.RoomNumber,
                    b.NumberOfAdults,
                    b.NumberOfChildren,
                    b.TotalAmount,
                    b.DepositAmount,
                    b.DepositPaid,
                    b.Status,
                    b.PaymentStatus,
                    b.BookingDate,
                    b.IsSingleOccupancy,
                    b.SpecialRequests
                FROM Booking b
                INNER JOIN Guest g ON b.GuestId = g.Id
                ORDER BY b.BookingDate DESC";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dt.Columns.Add("StatusSearch", typeof(string));
                    dt.Columns.Add("PaymentStatusSearch", typeof(string));
                    foreach (DataRow row in dt.Rows)
                    {
                        row["StatusSearch"] = ((BookingStatus)Convert.ToInt32(row["Status"])).ToString();
                        row["PaymentStatusSearch"] = ((PaymentStatus)Convert.ToInt32(row["PaymentStatus"])).ToString();
                    }

                    ShowdataGridView.DataSource = dt;

                
                    if (ShowdataGridView.Columns.Contains("GuestId"))
                        ShowdataGridView.Columns["GuestId"].Visible = false;
                    ShowdataGridView.Columns["StatusSearch"].Visible = false;
                    ShowdataGridView.Columns["PaymentStatusSearch"].Visible = false;

                
                    if (ShowdataGridView.Columns.Contains("TotalAmount"))
                        ShowdataGridView.Columns["TotalAmount"].DefaultCellStyle.Format = "C2";
                    if (ShowdataGridView.Columns.Contains("DepositAmount"))
                        ShowdataGridView.Columns["DepositAmount"].DefaultCellStyle.Format = "C2";
                    if (ShowdataGridView.Columns.Contains("DepositPaid"))
                    {
                        ShowdataGridView.Columns["DepositPaid"].DefaultCellStyle.Format = "C2";
                        ShowdataGridView.Columns["DepositPaid"].ReadOnly = false;
                    }

              
                    if (ShowdataGridView.Columns.Contains("CheckInDate"))
                        ShowdataGridView.Columns["CheckInDate"].DefaultCellStyle.Format = "yyyy-MM-dd";
                    if (ShowdataGridView.Columns.Contains("CheckOutDate"))
                        ShowdataGridView.Columns["CheckOutDate"].DefaultCellStyle.Format = "yyyy-MM-dd";
                    if (ShowdataGridView.Columns.Contains("BookingDate"))
                        ShowdataGridView.Columns["BookingDate"].DefaultCellStyle.Format = "yyyy-MM-dd HH:mm";

                    foreach (DataGridViewColumn col in ShowdataGridView.Columns)
                    {
                        if (col.Name != "Status" && col.Name != "PaymentStatus" && col.Name != "DepositPaid")
                            col.ReadOnly = true;
                        else
                            col.ReadOnly = false;
                    }

                  
                    var statusMapping = new DataTable();
                    statusMapping.Columns.Add("Id", typeof(int));
                    statusMapping.Columns.Add("Name", typeof(string));
                    foreach (BookingStatus status in Enum.GetValues(typeof(BookingStatus)))
                        statusMapping.Rows.Add((int)status, status.ToString());

                    var paymentMapping = new DataTable();
                    paymentMapping.Columns.Add("Id", typeof(int));
                    paymentMapping.Columns.Add("Name", typeof(string));
                    foreach (PaymentStatus status in Enum.GetValues(typeof(PaymentStatus)))
                        paymentMapping.Rows.Add((int)status, status.ToString());

                  
                    if (ShowdataGridView.Columns.Contains("Status"))
                    {
                        var statusColumn = new DataGridViewComboBoxColumn
                        {
                            Name = "Status",
                            HeaderText = "Status",
                            DataPropertyName = "Status",
                            ValueMember = "Id",
                            DisplayMember = "Name",
                            DataSource = statusMapping,
                            DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
                        };
                        int idx = ShowdataGridView.Columns["Status"].Index;
                        ShowdataGridView.Columns.Remove("Status");
                        ShowdataGridView.Columns.Insert(idx, statusColumn);
                    }

                   
                    if (ShowdataGridView.Columns.Contains("PaymentStatus"))
                    {
                        var paymentColumn = new DataGridViewComboBoxColumn
                        {
                            Name = "PaymentStatus",
                            HeaderText = "Payment Status",
                            DataPropertyName = "PaymentStatus",
                            ValueMember = "Id",
                            DisplayMember = "Name",
                            DataSource = paymentMapping,
                            DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
                        };
                        int idx = ShowdataGridView.Columns["PaymentStatus"].Index;
                        ShowdataGridView.Columns.Remove("PaymentStatus");
                        ShowdataGridView.Columns.Insert(idx, paymentColumn);
                    }

                    ShowdataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

                    ShowdataGridView.CellValueChanged -= ShowdataGridView_CellValueChanged;
                    ShowdataGridView.CellValueChanged += ShowdataGridView_CellValueChanged;

                 
                    ShowdataGridView.DataError -= ShowdataGridView_DataError;
                    ShowdataGridView.DataError += ShowdataGridView_DataError;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading bookings: {ex.Message}\n\nDetails: {ex.StackTrace}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

       
        private void ShowdataGridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            var row = ShowdataGridView.Rows[e.RowIndex];
            if (row.IsNewRow || row.Cells["BookingReference"].Value == null) return;

            try
            {
                string bookingRef = row.Cells["BookingReference"].Value.ToString();
                object depositValue = row.Cells["DepositPaid"].Value;
                object requiredValue = row.Cells["DepositAmount"].Value;
                object totalValue = row.Cells["TotalAmount"].Value;
                decimal depositPaid = depositValue == null || depositValue == DBNull.Value ? 0m : Convert.ToDecimal(depositValue);
                decimal depositRequired = requiredValue == null || requiredValue == DBNull.Value ? 0m : Convert.ToDecimal(requiredValue);
                decimal totalAmount = totalValue == null || totalValue == DBNull.Value ? 0m : Convert.ToDecimal(totalValue);
                int status = Convert.ToInt32(row.Cells["Status"].Value ?? (int)BookingStatus.Unconfirmed);
                int paymentStatus = Convert.ToInt32(row.Cells["PaymentStatus"].Value ?? (int)PaymentStatus.Pending);

                if (status == (int)BookingStatus.Cancelled)
                {
                    DialogResult cancelResult = MessageBox.Show(
                        $"Are you sure you want to cancel booking {bookingRef}?",
                        "Confirm Cancellation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (cancelResult == DialogResult.Yes && !_services.BookingService.CancelBooking(bookingRef))
                        MessageBox.Show("The booking could not be cancelled.", "Cancellation Failed",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);

                    LoadBookingsGrid();
                    return;
                }

                bool invalidPayment = depositPaid < 0 || depositPaid > totalAmount ||
                    (paymentStatus == (int)PaymentStatus.Paid && depositPaid < depositRequired) ||
                    (status == (int)BookingStatus.Confirmed &&
                        (paymentStatus != (int)PaymentStatus.Paid || depositPaid < depositRequired)) ||
                    (paymentStatus == (int)PaymentStatus.Refunded && status != (int)BookingStatus.Cancelled);

                if (invalidPayment)
                {
                    MessageBox.Show("A booking needs a valid deposit before it can be marked as paid or confirmed.",
                        "Invalid Booking Update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    LoadBookingsGrid();
                    return;
                }

                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(@"
                    UPDATE Booking
                    SET DepositPaid = @DepositPaid, Status = @Status, PaymentStatus = @PaymentStatus
                    WHERE BookingReference = @BookingReference", connection))
                {
                    command.Parameters.AddWithValue("@DepositPaid", depositPaid);
                    command.Parameters.AddWithValue("@Status", status);
                    command.Parameters.AddWithValue("@PaymentStatus", paymentStatus);
                    command.Parameters.AddWithValue("@BookingReference", bookingRef);
                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not save the booking update: {ex.Message}", "Update Failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                LoadBookingsGrid();
            }
        }

       
        private void ShowdataGridView_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }


        #region showing and hiding of fields
        private void HideAllInputFields()
        {
            NameLabel.Visible = false;
            NameTextBox.Visible = false;
            SurnameLabel.Visible = false;
            surnametextbox.Visible = false;
            EmailLabel.Visible = false;
            emailtextbox.Visible = false;
            PhoneNumberLabel.Visible = false;
            phonetextbox.Visible = false;
            AddressLabel.Visible = false;
            addresstextbox.Visible = false;
            CheckInLabel.Visible = false;
            checkindp.Visible = false;
            checkoutlabel.Visible = false;
            checkoutdp.Visible = false;
            NoOfAdultsLabel.Visible = false;
            adultstextbox.Visible = false;
            Childrenlabel.Visible = false;
            childrentextbox.Visible = false;
            Occupancylabel.Visible = false;
            YesNoComboBox.Visible = false;
            SpecialRequestlabel.Visible = false;
            specialrequestTextbox.Visible = false;
            CreditCardlabel.Visible = false;
            creditTextbox.Visible = false;
            SubmitButton.Visible = false;
            guna2TextBox1.Visible = false;
            IdNumLabel.Visible = false;
        }

        private void ShowAllInputFields()
        {
            NameLabel.Visible = true;
            NameTextBox.Visible = true;
            SurnameLabel.Visible = true;
            surnametextbox.Visible = true;
            EmailLabel.Visible = true;
            emailtextbox.Visible = true;
            PhoneNumberLabel.Visible = true;
            phonetextbox.Visible = true;
            AddressLabel.Visible = true;
            addresstextbox.Visible = true;
            CheckInLabel.Visible = true;
            checkindp.Visible = true;
            checkoutlabel.Visible = true;
            checkoutdp.Visible = true;
            NoOfAdultsLabel.Visible = true;
            adultstextbox.Visible = true;
            Childrenlabel.Visible = true;
            childrentextbox.Visible = true;
            Occupancylabel.Visible = true;
            YesNoComboBox.Visible = true;
            SpecialRequestlabel.Visible = true;
            specialrequestTextbox.Visible = true;
            CreditCardlabel.Visible = true;
            creditTextbox.Visible = true;
            SubmitButton.Visible = true;
            guna2TextBox1.Visible = true;
            IdNumLabel.Visible = true;
        }
        #endregion

        private void ClearAllFields()
        {
            NameTextBox.Clear();
            surnametextbox.Clear();
            emailtextbox.Clear();
            phonetextbox.Clear();
            addresstextbox.Clear();
            checkindp.Value = DateTime.Today;
            checkoutdp.Value = DateTime.Today.AddDays(1);
            adultstextbox.Clear();
            childrentextbox.Clear();
            YesNoComboBox.SelectedIndex = -1;
            specialrequestTextbox.Clear();
            creditTextbox.Clear();
            selectedBookingRef = null;

            NameTextBox.ReadOnly = false;
            surnametextbox.ReadOnly = false;
            emailtextbox.ReadOnly = false;
            phonetextbox.ReadOnly = false;
            addresstextbox.ReadOnly = false;
        }

        private void MakeBookingButton_Click_1(object sender, EventArgs e)
        {
            
            using (NewExistGuest choiceForm = new NewExistGuest(this))
            {
                choiceForm.ShowDialog();
            }
        }

        private void SubmitButton_Click(object sender, EventArgs e)
        {
            if (isInMakeBookingMode)
            {
                HandleMakeBooking();
            }
            else if (isInUpdateMode)
            {
                HandleUpdateBooking();
            }
        }

        private void HandleMakeBooking()
        {
            try
            {
                if (!ValidateInputs()) return;

                var checkIn = checkindp.Value.Date;
                var checkOut = checkoutdp.Value.Date;
                if (_services.BookingService.GetAvailableRooms(checkIn, checkOut).Count == 0)
                {
                    MessageBox.Show("No rooms are available for the selected dates.", "No Availability",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                bool isExistingGuest = NameTextBox.ReadOnly;
                Guest guest;

                if (isExistingGuest)
                {
                    guest = _services.GuestService.GetGuestByEmail(emailtextbox.Text.Trim());
                    if (guest == null)
                    {
                        MessageBox.Show("Error: Could not find guest information.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                else
                {
                    guest = _services.GuestService.GetGuestByEmail(emailtextbox.Text.Trim());

                    if (guest == null)
                    {
                        guest = _services.GuestService.RegisterNewGuest(
                            NameTextBox.Text.Trim(),
                            surnametextbox.Text.Trim(),
                            emailtextbox.Text.Trim(),
                            phonetextbox.Text.Trim(),
                            addresstextbox.Text.Trim(),
                            guna2TextBox1.Text.Trim()
                        );
                    }
                }

                int adults = int.Parse(adultstextbox.Text.Trim());
                int children = string.IsNullOrEmpty(childrentextbox.Text) ? 0 : int.Parse(childrentextbox.Text.Trim());
                bool singleOccupancy = YesNoComboBox.SelectedItem?.ToString() == "Yes";

                var result = _services.BookingService.MakeBooking(
                    guest.GuestId,
                    checkindp.Value.Date,
                    checkoutdp.Value.Date,
                    adults,
                    children,
                    singleOccupancy,
                    specialrequestTextbox.Text.Trim()
                );

                if (result.Success)
                {
                    bool bookingConfirmed = false;
                    // Get the booking to find which room was assigned
                    var booking = _services.BookingService.GetBookingDetails(result.BookingReference);

                    if (booking != null)
                    {
                        // Update room availability
                        var room = _services.RoomRepository.GetByNumber(booking.RoomNumber);
                        if (room != null)
                        {
                            // Note: Room availability is date-based, not a simple on/off
                            // The system already handles this through the booking dates
                            // No need to change room.IsAvailable here
                        }

                        // Handle credit card and deposit
                        if (!string.IsNullOrEmpty(creditTextbox.Text.Trim()) && creditTextbox.Text.Trim().Length >= 13)
                        {
                            bookingConfirmed = _services.BookingService.ConfirmBookingWithDeposit(
                                result.BookingReference,
                                result.DepositRequired,
                                creditTextbox.Text.Trim()
                            );

                            if (bookingConfirmed)
                            {
                                string lastFour = creditTextbox.Text.Trim();
                                if (lastFour.Length > 4)
                                    lastFour = lastFour.Substring(lastFour.Length - 4);

                                booking.SetCreditCardInfo(lastFour);
                                _services.BookingRepository.Update(booking);
                            }
                        }
                    }

                    string confirmationLetter = _services.BookingService.GenerateConfirmationLetter(result.BookingReference);

                    DialogResult letterResult = MessageBox.Show(
                        confirmationLetter + "\n\nWould you like to save this confirmation letter?",
                        bookingConfirmed ? "Booking Confirmed!" : "Booking Created",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);

                    if (letterResult == DialogResult.Yes)
                    {
                        SaveConfirmationLetter(confirmationLetter, result.BookingReference);
                    }

                    LoadBookingsGrid();
                    HideAllInputFields();
                    ClearAllFields();
                    isInMakeBookingMode = false;
                }
                else
                {
                    MessageBox.Show(result.Message, "Booking Failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating booking: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Please enter guest first name", "Validation Error");
                return false;
            }
            if (string.IsNullOrWhiteSpace(surnametextbox.Text))
            {
                MessageBox.Show("Please enter guest surname", "Validation Error");
                return false;
            }
            if (string.IsNullOrWhiteSpace(emailtextbox.Text))
            {
                MessageBox.Show("Please enter email", "Validation Error");
                return false;
            }
            if (string.IsNullOrWhiteSpace(phonetextbox.Text))
            {
                MessageBox.Show("Please enter phone number", "Validation Error");
                return false;
            }
            if (string.IsNullOrWhiteSpace(addresstextbox.Text))
            {
                MessageBox.Show("Please enter address", "Validation Error");
                return false;
            }
            if (string.IsNullOrWhiteSpace(adultstextbox.Text) || !int.TryParse(adultstextbox.Text, out int adults) || adults < 1)
            {
                MessageBox.Show("Please enter valid number of adults (minimum 1)", "Validation Error");
                return false;
            }
            int children = 0;
            if (!string.IsNullOrWhiteSpace(childrentextbox.Text) &&
                (!int.TryParse(childrentextbox.Text, out children) || children < 0))
            {
                MessageBox.Show("Please enter a valid number of children (zero or more)", "Validation Error");
                return false;
            }
            if (adults > 4 || children > 4 - adults)
            {
                MessageBox.Show("A room can hold a maximum of four guests", "Validation Error");
                return false;
            }
            if (checkindp.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Check-in date cannot be in the past", "Validation Error");
                return false;
            }
            if (checkoutdp.Value.Date <= checkindp.Value.Date)
            {
                MessageBox.Show("Check-out date must be after check-in date", "Validation Error");
                return false;
            }
            if (YesNoComboBox.SelectedIndex == -1)
            {
                MessageBox.Show("Please select single occupancy option", "Validation Error");
                return false;
            }

            if (!IsValidEmail(emailtextbox.Text.Trim()))
            {
                MessageBox.Show("Enter Valid Email", "Validation Error");
                return false;
            }

            return true;
        }

        private void HandleUpdateBooking()
        {
            try
            {
                if (string.IsNullOrEmpty(selectedBookingRef))
                {
                    MessageBox.Show("No booking selected for update", "Error");
                    return;
                }

                if (!ValidateInputs()) return;

                var booking = _services.BookingService.GetBookingDetails(selectedBookingRef);
                if (booking == null)
                {
                    MessageBox.Show("Booking not found", "Error");
                    return;
                }

                Guest guestWithEmail = _services.GuestService.GetGuestByEmail(emailtextbox.Text.Trim());
                if (guestWithEmail != null && guestWithEmail.GuestId != booking.GuestId)
                {
                    MessageBox.Show("That email address belongs to another guest.", "Duplicate Email",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int adults = int.Parse(adultstextbox.Text.Trim());
                int children = string.IsNullOrWhiteSpace(childrentextbox.Text)
                    ? 0
                    : int.Parse(childrentextbox.Text.Trim());
                bool singleOccupancy = YesNoComboBox.SelectedItem?.ToString() == "Yes";

                bool success = _services.BookingService.ChangeBooking(
                    selectedBookingRef,
                    checkindp.Value.Date,
                    checkoutdp.Value.Date,
                    adults,
                    children,
                    singleOccupancy,
                    specialrequestTextbox.Text.Trim()
                );

                if (success)
                {
                    bool guestUpdated = _services.GuestService.UpdateGuestDetails(
                        booking.GuestId,
                        NameTextBox.Text.Trim(),
                        surnametextbox.Text.Trim(),
                        emailtextbox.Text.Trim(),
                        phonetextbox.Text.Trim(),
                        addresstextbox.Text.Trim(),
                        guna2TextBox1.Text.Trim()
                    );

                    if (!guestUpdated)
                    {
                        MessageBox.Show("The booking dates, guest count and price were saved, but the guest contact details could not be updated.",
                            "Guest Details Not Saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        LoadBookingsGrid();
                        HideAllInputFields();
                        ClearAllFields();
                        isInUpdateMode = false;
                        MakeBookingButton.Enabled = true;
                        return;
                    }

                   
                    string confirmationLetter = _services.BookingService.GenerateConfirmationLetter(selectedBookingRef);

                   
                    DialogResult result = MessageBox.Show(
                        confirmationLetter + "\n\nWould you like to save this confirmation letter?",
                        "Booking Updated Successfully!",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);

                    if (result == DialogResult.Yes)
                    {
                        SaveConfirmationLetter(confirmationLetter, selectedBookingRef);
                        
                    }

                    LoadBookingsGrid();
                    HideAllInputFields();
                    ClearAllFields();
                    isInUpdateMode = false;
                    MakeBookingButton.Enabled = true;

                }
                else
                {
                    MessageBox.Show("Failed to update booking. Room may not be available for new dates.",
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating booking: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

       
        private void SaveConfirmationLetter(string content, string bookingRef)
        {
            try
            {
                SaveFileDialog saveDialog = new SaveFileDialog
                {
                    Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*",
                    DefaultExt = "txt",
                    FileName = $"Booking_Confirmation_{bookingRef}_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
                };

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    System.IO.File.WriteAllText(saveDialog.FileName, content);
                    MessageBox.Show($"Confirmation letter saved successfully to:\n{saveDialog.FileName}",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving confirmation letter: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdatebookingButton_Click_1(object sender, EventArgs e)
        {
            if (ShowdataGridView.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a booking to update", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DataGridViewRow row = ShowdataGridView.SelectedRows[0];
                selectedBookingRef = row.Cells["BookingReference"].Value.ToString();

                var booking = _services.BookingService.GetBookingDetails(selectedBookingRef);
                if (booking == null)
                {
                    MessageBox.Show("Could not load booking details", "Error");
                    return;
                }

                var guest = _services.GuestService.GetGuestById(booking.GuestId);
                if (guest == null)
                {
                    MessageBox.Show("Could not load guest details", "Error");
                    return;
                }

                NameTextBox.Text = guest.FirstName;
                surnametextbox.Text = guest.LastName;
                emailtextbox.Text = guest.Email;
                phonetextbox.Text = guest.Phone;
                addresstextbox.Text = guest.Address;
                guna2TextBox1.Text = guest.IdNum;
                checkindp.Value = booking.CheckInDate;
                checkoutdp.Value = booking.CheckOutDate;
                adultstextbox.Text = booking.NumberOfAdults.ToString();
                childrentextbox.Text = booking.NumberOfChildren.ToString();
                YesNoComboBox.SelectedItem = booking.IsSingleOccupancy ? "Yes" : "No";
                specialrequestTextbox.Text = booking.SpecialRequests ?? "";
                creditTextbox.Text = guest.CreditCardLastFourDigits ?? "";

                ShowAllInputFields();
                CreditCardlabel.Visible = false;
                creditTextbox.Visible = false;
                isInUpdateMode = true;
                isInMakeBookingMode = false;


                SubmitButton.Text = "Save Changes";
                SubmitButton.FillColor = Color.Green;
                UpdatebookingButton.Text = "SAVE";
                UpdatebookingButton.FillColor = Color.Green;
                CancelBookingButton.Text = "CANCEL EDIT";
                CancelBookingButton.FillColor = Color.Red;
                MakeBookingButton.Enabled = false;

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading booking for update: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CancelBookingButton_Click_1(object sender, EventArgs e)
        {
            if (isInUpdateMode || isInMakeBookingMode)
            {
                HideAllInputFields();
                ClearAllFields();
                isInUpdateMode = false;
                isInMakeBookingMode = false;

                UpdatebookingButton.Text = "UPDATE BOOKING";
                UpdatebookingButton.FillColor = Color.FromArgb(0, 126, 249);
                CancelBookingButton.Text = "CANCEL";
                CancelBookingButton.FillColor = Color.FromArgb(0, 126, 249);
                return;
            }

            if (ShowdataGridView.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a booking to cancel", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string bookingRef = ShowdataGridView.SelectedRows[0].Cells["BookingReference"].Value.ToString();

            DialogResult result = MessageBox.Show(
                $"Are you sure you want to cancel booking {bookingRef}?",
                "Confirm Cancellation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                bool success = _services.BookingService.CancelBooking(bookingRef);

                if (success)
                {
                    MessageBox.Show("Booking cancelled successfully", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadBookingsGrid();
                }
                else
                {
                    MessageBox.Show("Failed to cancel booking", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void checkindp_ValueChanged(object sender, EventArgs e)
        {
            if (checkoutdp.Value.Date <= checkindp.Value.Date)
            {
                checkoutdp.Value = checkindp.Value.AddDays(1);
            }
            checkoutdp.MinDate = checkindp.Value.AddDays(1);
        }

        public void SearchBookings(string searchText)
        {
            try
            {
                DataTable dt = (DataTable)ShowdataGridView.DataSource;
                if (dt == null) return;

                if (string.IsNullOrWhiteSpace(searchText))
                {
                    dt.DefaultView.RowFilter = string.Empty;
                    return;
                }

                string pattern = searchText.Trim()
                    .Replace("'", "''")
                    .Replace("[", "[[]")
                    .Replace("]", "[]]")
                    .Replace("%", "[%]")
                    .Replace("*", "[*]");

                dt.DefaultView.RowFilter =
                    $"BookingReference LIKE '%{pattern}%' OR " +
                    $"GuestName LIKE '%{pattern}%' OR " +
                    $"GuestEmail LIKE '%{pattern}%' OR " +
                    $"StatusSearch LIKE '%{pattern}%' OR " +
                    $"PaymentStatusSearch LIKE '%{pattern}%' OR " +
                    $"CONVERT(RoomNumber, 'System.String') LIKE '%{pattern}%'";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Search error: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void StartNewGuestBooking()
        {
            isInMakeBookingMode = true;
            isInUpdateMode = false;
            ClearAllFields();
            ShowAllInputFields();
            SubmitButton.Text = "Submit Booking";
            SubmitButton.FillColor = Color.Lime;
        }

        public void StartExistingGuestBooking(Guest guest)
        {
            isInMakeBookingMode = true;
            isInUpdateMode = false;

            // Pre-fill guest details
            NameTextBox.Text = guest.FirstName;
            surnametextbox.Text = guest.LastName;
            emailtextbox.Text = guest.Email;
            phonetextbox.Text = guest.Phone;
            guna2TextBox1.Text = guest.IdNum;
            addresstextbox.Text = guest.Address;

            // Disable guest info fields
            NameTextBox.ReadOnly = true;
            surnametextbox.ReadOnly = true;
            emailtextbox.ReadOnly = true;
            phonetextbox.ReadOnly = true;
            addresstextbox.ReadOnly = true;

            ShowAllInputFields();
            SubmitButton.Text = "Submit Booking";
            SubmitButton.FillColor = Color.Lime;

            // Focus on booking-specific fields
            checkindp.Focus();
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
}
