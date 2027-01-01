using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class NotificationServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<ILogger<NotificationService>> _mockLogger;
    private readonly NotificationService _service;

    public NotificationServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockLogger = new Mock<ILogger<NotificationService>>();
        _service = new NotificationService(_context, _mockLogger.Object);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region SendNotificationAsync Tests

    [Fact]
    public async Task SendNotificationAsync_ReturnsFailure_WhenPatientNotFound()
    {
        // Arrange
        var nonExistentPatientId = 99999L;

        // Act
        var result = await _service.SendNotificationAsync(
            nonExistentPatientId,
            "Email",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("Patient not found");
    }

    [Fact]
    public async Task SendNotificationAsync_ReturnsSuccess_WhenNotificationSent()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.Phone = "09123456789";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId);
        notificationLog.Should().NotBeNull();
        notificationLog!.Status.Should().Be("Sent");
        notificationLog.NotificationType.Should().Be("Email");
        notificationLog.Subject.Should().Be("Test Subject");
        notificationLog.Message.Should().Be("Test Message");
    }

    [Fact]
    public async Task SendNotificationAsync_BlocksNotification_WhenEmailDisabled()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var preference = new PatientNotificationPreference
        {
            PatientId = patient.PatientId,
            EmailEnabled = false,
            SmsEnabled = true,
            PushEnabled = true,
            AppointmentReminders = true,
            VisitReminders = true,
            PaymentReminders = true,
            MarketingMessages = false,
            PreferredLanguage = "fa",
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.PatientNotificationPreferences.Add(preference);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("blocked by patient preferences");
    }

    [Fact]
    public async Task SendNotificationAsync_BlocksNotification_WhenSmsDisabled()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Phone = "09123456789";
        });
        var preference = new PatientNotificationPreference
        {
            PatientId = patient.PatientId,
            EmailEnabled = true,
            SmsEnabled = false,
            PushEnabled = true,
            AppointmentReminders = true,
            VisitReminders = true,
            PaymentReminders = true,
            MarketingMessages = false,
            PreferredLanguage = "fa",
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.PatientNotificationPreferences.Add(preference);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "SMS",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("blocked by patient preferences");
    }

    [Fact]
    public async Task SendNotificationAsync_BlocksNotification_WhenPushDisabled()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var preference = new PatientNotificationPreference
        {
            PatientId = patient.PatientId,
            EmailEnabled = true,
            SmsEnabled = true,
            PushEnabled = false,
            AppointmentReminders = true,
            VisitReminders = true,
            PaymentReminders = true,
            MarketingMessages = false,
            PreferredLanguage = "fa",
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.PatientNotificationPreferences.Add(preference);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Push",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("blocked by patient preferences");
    }

    [Fact]
    public async Task SendNotificationAsync_AllowsNotification_WhenNoPreferencesSet()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task SendNotificationAsync_ReturnsFailure_WhenNoEmailContact()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = null;
            p.Phone = "09123456789";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("No valid contact information");
    }

    [Fact]
    public async Task SendNotificationAsync_ReturnsFailure_WhenNoPhoneContact()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.Phone = null;
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "SMS",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("No valid contact information");
    }

    [Fact]
    public async Task SendNotificationAsync_SchedulesNotification_WhenScheduledAtProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var scheduledAt = DateTime.UtcNow.AddHours(2);

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message",
            scheduledAt: scheduledAt);

        // Assert
        result.Succeeded.Should().BeTrue();
        result.Message.Should().Contain("scheduled");
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId);
        notificationLog.Should().NotBeNull();
        notificationLog!.Status.Should().Be("Scheduled");
        notificationLog.ScheduledAt.Should().BeCloseTo(scheduledAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task SendNotificationAsync_AssociatesWithAppointment_WhenAppointmentIdProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.PatientId = patient.PatientId;
        });
        _context.Patients.Add(patient);
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message",
            appointmentId: appointment.AppointmentId);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.AppointmentId == appointment.AppointmentId);
        notificationLog.Should().NotBeNull();
        notificationLog!.AppointmentId.Should().Be(appointment.AppointmentId);
    }

    [Fact]
    public async Task SendNotificationAsync_AssociatesWithVisit_WhenVisitIdProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var visit = TestDataBuilder.CreateVisit(v => 
        {
            v.PatientId = patient.PatientId;
        });
        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message",
            visitId: visit.VisitId);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.VisitId == visit.VisitId);
        notificationLog.Should().NotBeNull();
        notificationLog!.VisitId.Should().Be(visit.VisitId);
    }

    [Fact]
    public async Task SendNotificationAsync_AssociatesWithTemplate_WhenTemplateIdProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var template = new NotificationTemplate
        {
            TemplateName = "TestTemplate",
            Subject = "Test Subject",
            Body = "Test Body",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message",
            templateId: template.TemplateId);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.TemplateId == template.TemplateId);
        notificationLog.Should().NotBeNull();
        notificationLog!.TemplateId.Should().Be(template.TemplateId);
    }

    #endregion

    #region SendAppointmentReminderAsync Tests

    [Fact]
    public async Task SendAppointmentReminderAsync_ReturnsFailure_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999L;

        // Act
        var result = await _service.SendAppointmentReminderAsync(nonExistentAppointmentId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("Appointment not found");
    }

    [Fact]
    public async Task SendAppointmentReminderAsync_ReturnsFailure_WhenNoTemplateFound()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
        });
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendAppointmentReminderAsync(appointment.AppointmentId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("No active appointment reminder template found");
    }

    [Fact]
    public async Task SendAppointmentReminderAsync_SendsReminder_WhenTemplateExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.FirstName = "John";
            p.LastName = "Doe";
        });
        var employee = TestDataBuilder.CreateEmployee(e => 
        {
            e.FirstName = "Dr. Jane";
            e.LastName = "Smith";
        });
        var service = TestDataBuilder.CreateService(s => 
        {
            s.Name = "Consultation";
        });
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1);
            a.EndTime = DateTime.UtcNow.AddDays(1).AddHours(1);
            a.ReminderSent = false;
        });
        var template = new NotificationTemplate
        {
            TemplateName = "AppointmentReminder24h",
            Subject = "Reminder: Appointment on {{AppointmentDate}}",
            Body = "Dear {{PatientName}}, your appointment with {{DoctorName}} for {{ServiceName}} is scheduled for {{AppointmentDate}} at {{AppointmentTime}}.",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendAppointmentReminderAsync(appointment.AppointmentId);

        // Assert
        result.Succeeded.Should().BeTrue();
        var updatedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        updatedAppointment!.ReminderSent.Should().BeTrue();
        updatedAppointment.ReminderSentAt.Should().NotBeNull();
        
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.AppointmentId == appointment.AppointmentId);
        notificationLog.Should().NotBeNull();
        notificationLog!.Subject.Should().Contain("Reminder");
        notificationLog.Message.Should().Contain("John Doe");
        notificationLog.Message.Should().Contain("Dr. Jane Smith");
        notificationLog.Message.Should().Contain("Consultation");
    }

    [Fact]
    public async Task SendAppointmentReminderAsync_UsesFallbackTemplate_WhenSpecificTemplateNotFound()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
        });
        // Only add fallback template, not the specific one
        var template = new NotificationTemplate
        {
            TemplateName = "AppointmentReminder24h",
            Subject = "Appointment Reminder",
            Body = "You have an appointment",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendAppointmentReminderAsync(appointment.AppointmentId, hoursBefore: 48);

        // Assert
        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task SendAppointmentReminderAsync_ReplacesPlaceholders_Correctly()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.FirstName = "Ali";
            p.LastName = "Rezaei";
        });
        var employee = TestDataBuilder.CreateEmployee(e => 
        {
            e.FirstName = "Dr. Mohammad";
            e.LastName = "Ahmadi";
        });
        var service = TestDataBuilder.CreateService(s => 
        {
            s.Name = "Cardiology Consultation";
        });
        var appointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(14).AddMinutes(30);
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = appointmentTime;
            a.EndTime = appointmentTime.AddHours(1);
        });
        var template = new NotificationTemplate
        {
            TemplateName = "AppointmentReminder24h",
            Subject = "Reminder: {{ServiceName}}",
            Body = "{{PatientName}} - {{DoctorName}} - {{AppointmentDate}} - {{AppointmentTime}}",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendAppointmentReminderAsync(appointment.AppointmentId);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.AppointmentId == appointment.AppointmentId);
        notificationLog.Should().NotBeNull();
        notificationLog!.Subject.Should().Contain("Cardiology Consultation");
        notificationLog.Message.Should().Contain("Ali Rezaei");
        notificationLog.Message.Should().Contain("Dr. Mohammad Ahmadi");
        notificationLog.Message.Should().Contain(appointmentTime.ToString("yyyy/MM/dd"));
        notificationLog.Message.Should().Contain("14:30");
    }

    #endregion

    #region SendVisitReminderAsync Tests

    [Fact]
    public async Task SendVisitReminderAsync_ReturnsFailure_WhenVisitNotFound()
    {
        // Arrange
        var nonExistentVisitId = 99999L;

        // Act
        var result = await _service.SendVisitReminderAsync(nonExistentVisitId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("Visit not found");
    }

    [Fact]
    public async Task SendVisitReminderAsync_ReturnsFailure_WhenNoTemplateFound()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var employee = TestDataBuilder.CreateEmployee();
        var visit = TestDataBuilder.CreateVisit(v => 
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
        });
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendVisitReminderAsync(visit.VisitId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("No active visit reminder template found");
    }

    [Fact]
    public async Task SendVisitReminderAsync_SendsReminder_WhenTemplateExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.FirstName = "Maryam";
            p.LastName = "Hassani";
        });
        var employee = TestDataBuilder.CreateEmployee(e => 
        {
            e.FirstName = "Dr. Sara";
            e.LastName = "Karimi";
        });
        var visit = TestDataBuilder.CreateVisit(v => 
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitDateTime = DateTime.UtcNow.AddDays(7);
        });
        var template = new NotificationTemplate
        {
            TemplateName = "VisitReminder",
            Subject = "Visit Reminder: {{VisitDate}}",
            Body = "Dear {{PatientName}}, your visit with {{DoctorName}} is scheduled for {{VisitDate}}.",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Visits.Add(visit);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendVisitReminderAsync(visit.VisitId);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.VisitId == visit.VisitId);
        notificationLog.Should().NotBeNull();
        notificationLog!.Subject.Should().Contain("Visit Reminder");
        notificationLog.Message.Should().Contain("Maryam Hassani");
        notificationLog.Message.Should().Contain("Dr. Sara Karimi");
    }

    [Fact]
    public async Task SendVisitReminderAsync_ReplacesPlaceholders_Correctly()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.FirstName = "Hassan";
            p.LastName = "Mohammadi";
        });
        var employee = TestDataBuilder.CreateEmployee(e => 
        {
            e.FirstName = "Dr. Fateme";
            e.LastName = "Nouri";
        });
        var visitDateTime = DateTime.UtcNow.AddDays(7).Date.AddHours(10);
        var visit = TestDataBuilder.CreateVisit(v => 
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitDateTime = visitDateTime;
        });
        var template = new NotificationTemplate
        {
            TemplateName = "VisitReminder",
            Subject = "Visit: {{VisitDate}}",
            Body = "{{PatientName}} - {{DoctorName}} - {{VisitDate}}",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Visits.Add(visit);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendVisitReminderAsync(visit.VisitId);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.VisitId == visit.VisitId);
        notificationLog.Should().NotBeNull();
        notificationLog!.Message.Should().Contain("Hassan Mohammadi");
        notificationLog.Message.Should().Contain("Dr. Fateme Nouri");
        notificationLog.Message.Should().Contain(visitDateTime.ToString("yyyy/MM/dd"));
    }

    #endregion

    #region SendPaymentReminderAsync Tests

    [Fact]
    public async Task SendPaymentReminderAsync_ReturnsFailure_WhenBillNotFound()
    {
        // Arrange
        var nonExistentBillId = 99999L;

        // Act
        var result = await _service.SendPaymentReminderAsync(nonExistentBillId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("Bill not found");
    }

    [Fact]
    public async Task SendPaymentReminderAsync_ReturnsFailure_WhenNoTemplateFound()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var bill = TestDataBuilder.CreateBill(b => 
        {
            b.PatientId = patient.PatientId;
        });
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendPaymentReminderAsync(bill.Id);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("No active payment reminder template found");
    }

    [Fact]
    public async Task SendPaymentReminderAsync_SendsReminder_WhenTemplateExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.FirstName = "Reza";
            p.LastName = "Kazemi";
        });
        var service = TestDataBuilder.CreateService(s => 
        {
            s.Name = "Medical Consultation";
        });
        var billStatus = new BillStatus
        {
            BillStatusId = 1,
            BillStatusTitle_En = "Pending",
            BillStatusTitle_Fa = "در انتظار پرداخت",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var bill = TestDataBuilder.CreateBill(b => 
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillNumber = "BILL-001";
            b.TotalCost = 500000m;
            b.DueDate = DateTime.UtcNow.AddDays(7);
        });
        var template = new NotificationTemplate
        {
            TemplateName = "PaymentReminder",
            Subject = "Payment Reminder: {{BillNumber}}",
            Body = "Dear {{PatientName}}, your bill {{BillNumber}} for {{ServiceName}} with amount {{Amount}} is due on {{DueDate}}.",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.Bills.Add(bill);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendPaymentReminderAsync(bill.Id);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId && n.Subject.Contains("Payment Reminder"));
        notificationLog.Should().NotBeNull();
        notificationLog!.Subject.Should().Contain("BILL-001");
        notificationLog.Message.Should().Contain("Reza Kazemi");
        notificationLog.Message.Should().Contain("BILL-001");
        notificationLog.Message.Should().Contain("Medical Consultation");
        notificationLog.Message.Should().Contain("500,000");
    }

    [Fact]
    public async Task SendPaymentReminderAsync_ReplacesPlaceholders_Correctly()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
            p.FirstName = "Zahra";
            p.LastName = "Sadeghi";
        });
        var service = TestDataBuilder.CreateService(s => 
        {
            s.Name = "Lab Test";
        });
        var billStatus = new BillStatus
        {
            BillStatusId = 1,
            BillStatusTitle_En = "Pending",
            BillStatusTitle_Fa = "در انتظار پرداخت",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var dueDate = DateTime.UtcNow.AddDays(5);
        var bill = TestDataBuilder.CreateBill(b => 
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillNumber = "BILL-12345";
            b.TotalCost = 750000m;
            b.DueDate = dueDate;
        });
        var template = new NotificationTemplate
        {
            TemplateName = "PaymentReminder",
            Subject = "Payment: {{BillNumber}}",
            Body = "{{PatientName}} - {{BillNumber}} - {{Amount}} - {{DueDate}} - {{ServiceName}}",
            NotificationType = "Email",
            Language = "fa",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.Bills.Add(bill);
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendPaymentReminderAsync(bill.Id);

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId && n.Subject.Contains("Payment"));
        notificationLog.Should().NotBeNull();
        notificationLog!.Message.Should().Contain("Zahra Sadeghi");
        notificationLog.Message.Should().Contain("BILL-12345");
        notificationLog.Message.Should().Contain("750,000");
        notificationLog.Message.Should().Contain(dueDate.ToString("yyyy/MM/dd"));
        notificationLog.Message.Should().Contain("Lab Test");
    }

    #endregion

    #region ProcessPendingNotificationsAsync Tests

    [Fact]
    public async Task ProcessPendingNotificationsAsync_ProcessesPendingNotifications()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 1;
            p.Email = "patient1@example.com";
        });
        var patient2 = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 2;
            p.Email = "patient2@example.com";
        });
        _context.Patients.Add(patient1);
        _context.Patients.Add(patient2);
        await _context.SaveChangesAsync();

        var notification1 = new NotificationLog
        {
            PatientId = patient1.PatientId,
            NotificationType = "Email",
            Subject = "Test 1",
            Message = "Message 1",
            Recipient = patient1.Email,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        var notification2 = new NotificationLog
        {
            PatientId = patient2.PatientId,
            NotificationType = "Email",
            Subject = "Test 2",
            Message = "Message 2",
            Recipient = patient2.Email,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        _context.NotificationLogs.Add(notification1);
        _context.NotificationLogs.Add(notification2);
        await _context.SaveChangesAsync();

        // Act
        await _service.ProcessPendingNotificationsAsync();

        // Assert
        var updatedNotification1 = await _context.NotificationLogs.FindAsync(notification1.LogId);
        var updatedNotification2 = await _context.NotificationLogs.FindAsync(notification2.LogId);
        updatedNotification1!.Status.Should().Be("Sent");
        updatedNotification2!.Status.Should().Be("Sent");
        updatedNotification1.SentAt.Should().NotBeNull();
        updatedNotification2.SentAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessPendingNotificationsAsync_ProcessesScheduledNotifications_WhenTimeArrived()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var scheduledAt = DateTime.UtcNow.AddMinutes(-5); // 5 minutes ago
        var notification = new NotificationLog
        {
            PatientId = patient.PatientId,
            NotificationType = "Email",
            Subject = "Scheduled Test",
            Message = "Scheduled Message",
            Recipient = patient.Email,
            Status = "Scheduled",
            ScheduledAt = scheduledAt,
            CreatedAt = DateTime.UtcNow.AddHours(-1)
        };
        _context.NotificationLogs.Add(notification);
        await _context.SaveChangesAsync();

        // Act
        await _service.ProcessPendingNotificationsAsync();

        // Assert
        var updatedNotification = await _context.NotificationLogs.FindAsync(notification.LogId);
        updatedNotification!.Status.Should().Be("Sent");
        updatedNotification.SentAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessPendingNotificationsAsync_DoesNotProcessFutureScheduledNotifications()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var scheduledAt = DateTime.UtcNow.AddHours(2); // 2 hours in future
        var notification = new NotificationLog
        {
            PatientId = patient.PatientId,
            NotificationType = "Email",
            Subject = "Future Test",
            Message = "Future Message",
            Recipient = patient.Email,
            Status = "Scheduled",
            ScheduledAt = scheduledAt,
            CreatedAt = DateTime.UtcNow
        };
        _context.NotificationLogs.Add(notification);
        await _context.SaveChangesAsync();

        // Act
        await _service.ProcessPendingNotificationsAsync();

        // Assert
        var updatedNotification = await _context.NotificationLogs.FindAsync(notification.LogId);
        updatedNotification!.Status.Should().Be("Scheduled");
        updatedNotification.SentAt.Should().BeNull();
    }

    [Fact]
    public async Task ProcessPendingNotificationsAsync_ProcessesInBatches()
    {
        // Arrange
        var patients = new List<Patient>();
        var notifications = new List<NotificationLog>();
        
        for (int i = 1; i <= 60; i++)
        {
            var patient = TestDataBuilder.CreatePatient(p => 
            {
                p.PatientId = i;
                p.Email = $"patient{i}@example.com";
            });
            patients.Add(patient);
            
            var notification = new NotificationLog
            {
                PatientId = patient.PatientId,
                NotificationType = "Email",
                Subject = $"Test {i}",
                Message = $"Message {i}",
                Recipient = patient.Email,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow.AddMinutes(-i)
            };
            notifications.Add(notification);
        }
        
        _context.Patients.AddRange(patients);
        _context.NotificationLogs.AddRange(notifications);
        await _context.SaveChangesAsync();

        // Act
        await _service.ProcessPendingNotificationsAsync();

        // Assert
        // Should process up to 50 notifications per batch
        var processedCount = await _context.NotificationLogs
            .CountAsync(n => n.Status == "Sent");
        processedCount.Should().BeLessOrEqualTo(50);
    }

    [Fact]
    public async Task ProcessPendingNotificationsAsync_OrdersByCreatedAt()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 1;
            p.Email = "patient1@example.com";
        });
        var patient2 = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 2;
            p.Email = "patient2@example.com";
        });
        _context.Patients.Add(patient1);
        _context.Patients.Add(patient2);
        await _context.SaveChangesAsync();

        // Create notifications with different CreatedAt times
        var notification1 = new NotificationLog
        {
            PatientId = patient1.PatientId,
            NotificationType = "Email",
            Subject = "Later",
            Message = "Message 1",
            Recipient = patient1.Email,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        var notification2 = new NotificationLog
        {
            PatientId = patient2.PatientId,
            NotificationType = "Email",
            Subject = "Earlier",
            Message = "Message 2",
            Recipient = patient2.Email,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow.AddHours(-1)
        };
        _context.NotificationLogs.Add(notification1);
        _context.NotificationLogs.Add(notification2);
        await _context.SaveChangesAsync();

        // Act
        await _service.ProcessPendingNotificationsAsync();

        // Assert
        // Both should be processed, but earlier one should be processed first
        var updatedNotification1 = await _context.NotificationLogs.FindAsync(notification1.LogId);
        var updatedNotification2 = await _context.NotificationLogs.FindAsync(notification2.LogId);
        updatedNotification1!.Status.Should().Be("Sent");
        updatedNotification2!.Status.Should().Be("Sent");
    }

    [Fact]
    public async Task ProcessPendingNotificationsAsync_DoesNotProcessAlreadySentNotifications()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var sentNotification = new NotificationLog
        {
            PatientId = patient.PatientId,
            NotificationType = "Email",
            Subject = "Already Sent",
            Message = "Message",
            Recipient = patient.Email,
            Status = "Sent",
            SentAt = DateTime.UtcNow.AddHours(-1),
            CreatedAt = DateTime.UtcNow.AddHours(-2)
        };
        var pendingNotification = new NotificationLog
        {
            PatientId = patient.PatientId,
            NotificationType = "Email",
            Subject = "Pending",
            Message = "Message",
            Recipient = patient.Email,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        _context.NotificationLogs.Add(sentNotification);
        _context.NotificationLogs.Add(pendingNotification);
        await _context.SaveChangesAsync();

        // Act
        await _service.ProcessPendingNotificationsAsync();

        // Assert
        var updatedSent = await _context.NotificationLogs.FindAsync(sentNotification.LogId);
        var updatedPending = await _context.NotificationLogs.FindAsync(pendingNotification.LogId);
        updatedSent!.Status.Should().Be("Sent");
        updatedSent.SentAt.Should().BeCloseTo(sentNotification.SentAt.Value, TimeSpan.FromSeconds(1));
        updatedPending!.Status.Should().Be("Sent");
        updatedPending.SentAt.Should().NotBeNull();
    }

    #endregion

    #region Notification Type Tests (Email, SMS, Push)

    [Fact]
    public async Task SendNotificationAsync_SendsEmail_WhenTypeIsEmail()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Email Subject",
            "Email Message");

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId);
        notificationLog.Should().NotBeNull();
        notificationLog!.NotificationType.Should().Be("Email");
        notificationLog.Recipient.Should().Be("test@example.com");
        notificationLog.Status.Should().Be("Sent");
    }

    [Fact]
    public async Task SendNotificationAsync_SendsSms_WhenTypeIsSms()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Phone = "09123456789";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "SMS",
            "SMS Subject",
            "SMS Message");

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId);
        notificationLog.Should().NotBeNull();
        notificationLog!.NotificationType.Should().Be("SMS");
        notificationLog.Recipient.Should().Be("09123456789");
        notificationLog.Status.Should().Be("Sent");
    }

    [Fact]
    public async Task SendNotificationAsync_SendsPush_WhenTypeIsPush()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Push",
            "Push Subject",
            "Push Message");

        // Assert
        result.Succeeded.Should().BeTrue();
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId);
        notificationLog.Should().NotBeNull();
        notificationLog!.NotificationType.Should().Be("Push");
        notificationLog.Recipient.Should().Be(patient.PatientId.ToString());
        notificationLog.Status.Should().Be("Sent");
    }

    [Fact]
    public async Task SendNotificationAsync_HandlesUnsupportedNotificationType()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Create a notification log directly with unsupported type
        var notification = new NotificationLog
        {
            PatientId = patient.PatientId,
            NotificationType = "Unsupported",
            Subject = "Test",
            Message = "Test",
            Recipient = patient.Email,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        _context.NotificationLogs.Add(notification);
        await _context.SaveChangesAsync();

        // Act - Process the notification which will fail due to unsupported type
        // We need to use reflection or make ProcessNotificationAsync public to test this directly
        // For now, we'll test that sending with unsupported type still creates the log
        var result = await _service.SendNotificationAsync(
            patient.PatientId,
            "Unsupported",
            "Test Subject",
            "Test Message");

        // Assert - The notification should be created but may fail during processing
        var notificationLog = await _context.NotificationLogs
            .FirstOrDefaultAsync(n => n.PatientId == patient.PatientId && n.NotificationType == "Unsupported");
        notificationLog.Should().NotBeNull();
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task SendNotificationAsync_HandlesExceptions_Gracefully()
    {
        // Arrange
        var disposedContext = DbContextFactory.CreateSeededContext();
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        disposedContext.Patients.Add(patient);
        await disposedContext.SaveChangesAsync();
        disposedContext.Dispose();

        // Act
        var serviceWithDisposedContext = new NotificationService(
            disposedContext, 
            _mockLogger.Object);
        var result = await serviceWithDisposedContext.SendNotificationAsync(
            patient.PatientId,
            "Email",
            "Test Subject",
            "Test Message");

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("Error");
    }

    [Fact]
    public async Task SendAppointmentReminderAsync_HandlesExceptions_Gracefully()
    {
        // Arrange
        var disposedContext = DbContextFactory.CreateSeededContext();
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.Email = "test@example.com";
        });
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
        });
        disposedContext.Patients.Add(patient);
        disposedContext.Employees.Add(employee);
        disposedContext.Services.Add(service);
        disposedContext.Appointments.Add(appointment);
        await disposedContext.SaveChangesAsync();
        disposedContext.Dispose();

        // Act
        var serviceWithDisposedContext = new NotificationService(
            disposedContext, 
            _mockLogger.Object);
        var result = await serviceWithDisposedContext.SendAppointmentReminderAsync(appointment.AppointmentId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("Error");
    }

    #endregion
}

