using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using RoyaClinic.DAL.Models;
using System.Globalization;
using System.Text;

namespace RoyaClinic.Website.Services
{
    public class ExportService
    {
        private readonly ClinicDataContext _context;

        private readonly MoneyService _money;

        public ExportService(ClinicDataContext context, MoneyService money)
        {
            _money = money;
            _context = context;
        }

        /// <summary>
        /// Exports patients data to Excel format
        /// </summary>
        public async Task<byte[]> ExportPatientsToExcel(DateTime? startDate = null, DateTime? endDate = null, long? clinicBranchId = null)
        {
            var patients = await GetPatientsQuery(startDate, endDate, clinicBranchId).ToListAsync();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Patients");

            // Add headers
            worksheet.Cell(1, 1).Value = "Patient ID";
            worksheet.Cell(1, 2).Value = "First Name";
            worksheet.Cell(1, 3).Value = "Last Name";
            worksheet.Cell(1, 4).Value = "Phone";
            worksheet.Cell(1, 5).Value = "Email";
            worksheet.Cell(1, 6).Value = "Date of Birth";
            worksheet.Cell(1, 7).Value = "Gender";
            worksheet.Cell(1, 8).Value = "Address";
            worksheet.Cell(1, 9).Value = "Insurance Type";
            worksheet.Cell(1, 10).Value = "Registration Date";
            worksheet.Cell(1, 11).Value = "Is Active";

            // Style header row
            var headerRange = worksheet.Range(1, 1, 1, 11);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            // Add data
            for (int i = 0; i < patients.Count; i++)
            {
                var patient = patients[i];
                var row = i + 2;

                worksheet.Cell(row, 1).Value = patient.PatientId;
                worksheet.Cell(row, 2).Value = patient.FirstName;
                worksheet.Cell(row, 3).Value = patient.LastName;
                worksheet.Cell(row, 4).Value = patient.Phone;
                worksheet.Cell(row, 5).Value = patient.Email;
                worksheet.Cell(row, 6).Value = patient.DateOfBirth.ToString("yyyy-MM-dd");
                worksheet.Cell(row, 7).Value = patient.Gender?.GenderName;
                worksheet.Cell(row, 8).Value = $"{patient.Address}, {patient.City?.CityName}, {patient.State?.StateName}";
                worksheet.Cell(row, 9).Value = patient.Insurance?.InsuranceType?.InsuranceTypeTitle;
                worksheet.Cell(row, 10).Value = patient.CreatedAt.ToString("yyyy-MM-dd");
                worksheet.Cell(row, 11).Value = !patient.IsDeleted;
            }

            // Auto-fit columns
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Exports appointments data to Excel format
        /// </summary>
        public async Task<byte[]> ExportAppointmentsToExcel(DateTime? startDate = null, DateTime? endDate = null, long? clinicBranchId = null)
        {
            var appointments = await GetAppointmentsQuery(startDate, endDate, clinicBranchId).ToListAsync();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Appointments");

            // Add headers
            worksheet.Cell(1, 1).Value = "Appointment ID";
            worksheet.Cell(1, 2).Value = "Patient Name";
            worksheet.Cell(1, 3).Value = "Service";
            worksheet.Cell(1, 4).Value = "Practitioner";
            worksheet.Cell(1, 5).Value = "Start Time";
            worksheet.Cell(1, 6).Value = "End Time";
            worksheet.Cell(1, 7).Value = "Status";
            worksheet.Cell(1, 8).Value = "Room";
            worksheet.Cell(1, 9).Value = "Notes";
            worksheet.Cell(1, 10).Value = "Created Date";

            // Style header row
            var headerRange = worksheet.Range(1, 1, 1, 10);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            // Add data
            for (int i = 0; i < appointments.Count; i++)
            {
                var appointment = appointments[i];
                var row = i + 2;

                worksheet.Cell(row, 1).Value = appointment.AppointmentId;
                worksheet.Cell(row, 2).Value = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}";
                worksheet.Cell(row, 3).Value = appointment.Service.Name;
                worksheet.Cell(row, 4).Value = $"{appointment.Employee.FirstName} {appointment.Employee.LastName}";
                worksheet.Cell(row, 5).Value = appointment.StartTime.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 6).Value = appointment.EndTime.ToString("yyyy-MM-dd HH:mm");
                worksheet.Cell(row, 7).Value = appointment.AppointmentStatus.AppointmentStatusTitle_En;
                worksheet.Cell(row, 8).Value = appointment.Room?.RoomTitle;
                worksheet.Cell(row, 9).Value = appointment.TreatmentNotes;
                worksheet.Cell(row, 10).Value = appointment.CreatedAt.ToString("yyyy-MM-dd HH:mm");
            }

            // Auto-fit columns
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Exports bills data to Excel format
        /// </summary>
        public async Task<byte[]> ExportBillsToExcel(DateTime? startDate = null, DateTime? endDate = null, long? clinicBranchId = null)
        {
            var bills = await GetBillsQuery(startDate, endDate, clinicBranchId).ToListAsync();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Bills");

            // Add headers
            worksheet.Cell(1, 1).Value = "Bill Number";
            worksheet.Cell(1, 2).Value = "Patient Name";
            worksheet.Cell(1, 3).Value = $"Total Cost ({_money.Current.Title})";
            worksheet.Cell(1, 4).Value = "Insurance Coverage";
            worksheet.Cell(1, 5).Value = "Patient Pay";
            worksheet.Cell(1, 6).Value = "Status";
            worksheet.Cell(1, 7).Value = "Due Date";
            worksheet.Cell(1, 8).Value = "Created Date";
            worksheet.Cell(1, 9).Value = "Payment Method";

            // Style header row
            var headerRange = worksheet.Range(1, 1, 1, 9);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            // Add data
            for (int i = 0; i < bills.Count; i++)
            {
                var bill = bills[i];
                var row = i + 2;

                worksheet.Cell(row, 1).Value = bill.BillNumber;
                worksheet.Cell(row, 2).Value = bill.Patient != null ? $"{bill.Patient.FirstName} {bill.Patient.LastName}" :
                    bill.Visit?.Appointment?.Patient != null ? $"{bill.Visit.Appointment.Patient.FirstName} {bill.Visit.Appointment.Patient.LastName}" : "N/A";
                worksheet.Cell(row, 3).Value = _money.FromStored(bill.TotalCost);
                worksheet.Cell(row, 4).Value = _money.FromStored(bill.InsuranceCoverageAmount);
                worksheet.Cell(row, 5).Value = _money.FromStored(bill.PatientPayAmount > 0 ? bill.PatientPayAmount : bill.TotalCost - bill.InsuranceCoverageAmount);
                worksheet.Cell(row, 6).Value = bill.BillStatus?.StatusName;
                worksheet.Cell(row, 7).Value = bill.DueDate?.ToString("yyyy-MM-dd");
                worksheet.Cell(row, 8).Value = bill.CreatedAt.ToString("yyyy-MM-dd");
                worksheet.Cell(row, 9).Value = bill.PaymentMethod?.MethodName;
            }

            // Format currency columns
            worksheet.Column(3).Style.NumberFormat.Format = "$#,##0.00";
            worksheet.Column(4).Style.NumberFormat.Format = "$#,##0.00";
            worksheet.Column(5).Style.NumberFormat.Format = "$#,##0.00";

            // Auto-fit columns
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Exports data to CSV format
        /// </summary>
        public async Task<byte[]> ExportToCsv<T>(IQueryable<T> query, string[] headers, Func<T, object[]> rowMapper)
        {
            var data = await query.ToListAsync();

            using var memoryStream = new MemoryStream();
            using var writer = new StreamWriter(memoryStream, Encoding.UTF8);
            using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture));

            // Write headers
            foreach (var header in headers)
            {
                csv.WriteField(header);
            }
            csv.NextRecord();

            // Write data
            foreach (var item in data)
            {
                var values = rowMapper(item);
                foreach (var value in values)
                {
                    csv.WriteField(value);
                }
                csv.NextRecord();
            }

            writer.Flush();
            return memoryStream.ToArray();
        }

        /// <summary>
        /// Exports data to PDF format
        /// </summary>
        public async Task<byte[]> ExportToPdf<T>(IQueryable<T> query, string title, string[] headers, Func<T, object[]> rowMapper)
        {
            var data = await query.ToListAsync();

            using var document = new PdfDocument();
            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);
            var font = new XFont("Arial", 10);
            var boldFont = new XFont("Arial", 12, XFontStyleEx.Bold);
            var titleFont = new XFont("Arial", 16, XFontStyleEx.Bold);

            double yPosition = 50;
            double pageWidth = page.Width;
            double margin = 50;

            // Title
            gfx.DrawString(title, titleFont, XBrushes.Black, new XPoint(margin, yPosition));
            yPosition += 30;

            // Headers
            double columnWidth = (pageWidth - 2 * margin) / headers.Length;
            for (int i = 0; i < headers.Length; i++)
            {
                gfx.DrawString(headers[i], boldFont, XBrushes.Black, new XPoint(margin + i * columnWidth, yPosition));
            }
            yPosition += 20;

            // Data rows
            foreach (var item in data)
            {
                if (yPosition > page.Height - 50)
                {
                    // Add new page if needed
                    page = document.AddPage();
                    gfx = XGraphics.FromPdfPage(page);
                    yPosition = 50;
                }

                var values = rowMapper(item);
                for (int i = 0; i < values.Length && i < headers.Length; i++)
                {
                    string value = values[i]?.ToString() ?? "";
                    if (value.Length > 20) // Truncate long values
                        value = value.Substring(0, 17) + "...";

                    gfx.DrawString(value, font, XBrushes.Black, new XPoint(margin + i * columnWidth, yPosition));
                }
                yPosition += 15;
            }

            using var stream = new MemoryStream();
            document.Save(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Gets patients query with optional filters
        /// </summary>
        private IQueryable<Patient> GetPatientsQuery(DateTime? startDate = null, DateTime? endDate = null, long? clinicBranchId = null)
        {
            var query = _context.Patients
                .Include(p => p.Gender)
                .Include(p => p.City)
                .Include(p => p.State)
                .Include(p => p.Insurance)
                    .ThenInclude(i => i.InsuranceType)
                .Where(p => !p.IsDeleted);

            if (startDate.HasValue)
                query = query.Where(p => p.CreatedAt >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(p => p.CreatedAt <= endDate.Value);

            // Note: clinicBranchId filter will be added after multi-clinic implementation

            return query.OrderBy(p => p.LastName).ThenBy(p => p.FirstName);
        }

        /// <summary>
        /// Gets appointments query with optional filters
        /// </summary>
        private IQueryable<Appointment> GetAppointmentsQuery(DateTime? startDate = null, DateTime? endDate = null, long? clinicBranchId = null)
        {
            var query = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Service)
                .Include(a => a.Employee)
                .Include(a => a.AppointmentStatus)
                .Include(a => a.Room)
                .AsQueryable();

            if (startDate.HasValue)
                query = query.Where(a => a.StartTime.Date >= startDate.Value.Date);

            if (endDate.HasValue)
                query = query.Where(a => a.StartTime.Date <= endDate.Value.Date);

            // Note: clinicBranchId filter will be added after multi-clinic implementation

            return query.OrderBy(a => a.StartTime);
        }

        /// <summary>
        /// Gets bills query with optional filters
        /// </summary>
        private IQueryable<Bill> GetBillsQuery(DateTime? startDate = null, DateTime? endDate = null, long? clinicBranchId = null)
        {
            var query = _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Visit)
                    .ThenInclude(v => v.Appointment)
                        .ThenInclude(a => a.Patient)
                .Include(b => b.BillStatus)
                .Include(b => b.PaymentMethod)
                .AsQueryable();

            if (startDate.HasValue)
                query = query.Where(b => b.CreatedAt.Date >= startDate.Value.Date);

            if (endDate.HasValue)
                query = query.Where(b => b.CreatedAt.Date <= endDate.Value.Date);

            // Note: clinicBranchId filter will be added after multi-clinic implementation

            return query.OrderByDescending(b => b.CreatedAt);
        }
    }
}
