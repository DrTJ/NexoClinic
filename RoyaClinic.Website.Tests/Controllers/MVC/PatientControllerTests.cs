using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class PatientControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<MedicalHistoryService> _mockMedicalHistoryService;
    private readonly Mock<ExportService> _mockExportService;
    private readonly Mock<ClinicBranchService> _mockClinicBranchService;
    private readonly PatientController _controller;

    public PatientControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockMedicalHistoryService = new Mock<MedicalHistoryService>(_context);
        _mockExportService = new Mock<ExportService>(_context);
        _mockClinicBranchService = new Mock<ClinicBranchService>(_context, Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>());

        _controller = new PatientController(
            _context,
            _mockMedicalHistoryService.Object,
            _mockExportService.Object,
            _mockClinicBranchService.Object);

        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithPatients()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient(p => p.FirstName = "John");
        var patient2 = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 2;
            p.FirstName = "Jane";
            p.IsDeleted = false;
        });
        var deletedPatient = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 3;
            p.FirstName = "Deleted";
            p.IsDeleted = true;
        });

        _context.Patients.AddRange(patient1, patient2, deletedPatient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Patient>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(2);
        model.Should().NotContain(p => p.IsDeleted);
    }

    [Fact]
    public async Task Index_ReturnsEmptyList_WhenNoPatients()
    {
        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Patient>;
        model.Should().NotBeNull();
        model!.Should().BeEmpty();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenPatientExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Patient;
        model.Should().NotBeNull();
        model!.PatientId.Should().Be(patient.PatientId);
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.Details(null);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Act
        var result = await _controller.Details(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenPatientIsDeleted()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.IsDeleted = true);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(patient.PatientId);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Create Tests

    [Fact]
    public void Create_GET_ReturnsView_WithViewBagData()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity();
        var gender = TestDataBuilder.CreateGender();
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 1);
        var complementaryInsurance = TestDataBuilder.CreateInsurance(i => 
        {
            i.InsuranceId = 2;
            i.InsuranceTypeId = 2;
        });

        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.Genders.Add(gender);
        _context.Insurances.Add(insurance);
        _context.Insurances.Add(complementaryInsurance);
        _context.SaveChanges();

        // Act
        var result = _controller.Create();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.ViewBag.Cities.Should().NotBeNull();
        viewResult.ViewBag.States.Should().NotBeNull();
        viewResult.ViewBag.Genders.Should().NotBeNull();
        viewResult.ViewBag.Insurances.Should().NotBeNull();
        viewResult.ViewBag.ComplementaryInsurances.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_POST_WithValidModel_CreatesPatientAndRedirects()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        patient.PatientId = 0; // New patient

        // Act
        var result = await _controller.Create(patient);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(PatientController.Index));

        var createdPatient = await _context.Patients.FirstOrDefaultAsync(p => p.FirstName == patient.FirstName);
        createdPatient.Should().NotBeNull();
        createdPatient!.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task Create_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        patient.FirstName = ""; // Invalid
        _controller.ModelState.AddModelError("FirstName", "First name is required");

        // Act
        var result = await _controller.Create(patient);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(patient);
        _controller.ModelState.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Create_POST_SetsFirstVisitDate_WhenNotProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        patient.PatientId = 0;
        patient.FirstVisitDate = default;

        // Act
        var result = await _controller.Create(patient);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var createdPatient = await _context.Patients.FirstOrDefaultAsync(p => p.FirstName == patient.FirstName);
        createdPatient!.FirstVisitDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenPatientExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Patient;
        model.Should().NotBeNull();
        model!.PatientId.Should().Be(patient.PatientId);
    }

    [Fact]
    public async Task Edit_GET_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.Edit(null);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Edit_GET_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Act
        var result = await _controller.Edit(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Edit_POST_WithValidModel_UpdatesPatientAndRedirects()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        patient.FirstName = "UpdatedName";
        patient.LastName = "UpdatedLastName";

        // Act
        var result = await _controller.Edit(patient.PatientId, patient);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(PatientController.Index));

        var updatedPatient = await _context.Patients.FindAsync(patient.PatientId);
        updatedPatient!.FirstName.Should().Be("UpdatedName");
        updatedPatient.LastName.Should().Be("UpdatedLastName");
        updatedPatient.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task Edit_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        patient.FirstName = ""; // Invalid
        _controller.ModelState.AddModelError("FirstName", "First name is required");

        // Act
        var result = await _controller.Edit(patient.PatientId, patient);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(patient);
    }

    [Fact]
    public async Task Edit_POST_WithMismatchedId_ReturnsNotFound()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(999, patient);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Edit_POST_WhenPatientDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        patient.PatientId = 999;

        // Act
        var result = await _controller.Edit(999, patient);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_SoftDeletesPatientAndRedirects()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(patient.PatientId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(PatientController.Index));

        var deletedPatient = await _context.Patients.FindAsync(patient.PatientId);
        deletedPatient!.IsDeleted.Should().BeTrue();
        deletedPatient.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task Delete_POST_WhenPatientDoesNotExist_SetsErrorMessage()
    {
        // Act
        var result = await _controller.Delete(999);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        _controller.TempData["ErrorMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task Delete_POST_WhenPatientAlreadyDeleted_SetsErrorMessage()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.IsDeleted = true);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(patient.PatientId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        _controller.TempData["ErrorMessage"].Should().NotBeNull();
    }

    #endregion

    #region GetCitiesByState Tests

    [Fact]
    public void GetCitiesByState_ReturnsJson_WithCities()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        var city1 = TestDataBuilder.CreateCity(c => 
        {
            c.CityId = 1;
            c.StateId = state.StateId;
            c.CityName = "City1";
        });
        var city2 = TestDataBuilder.CreateCity(c => 
        {
            c.CityId = 2;
            c.StateId = state.StateId;
            c.CityName = "City2";
        });
        var city3 = TestDataBuilder.CreateCity(c => 
        {
            c.CityId = 3;
            c.StateId = 999; // Different state
            c.CityName = "City3";
        });

        _context.States.Add(state);
        _context.Cities.AddRange(city1, city2, city3);
        _context.SaveChanges();

        // Act
        var result = _controller.GetCitiesByState(state.StateId);

        // Assert
        result.Should().BeOfType<JsonResult>();
        var jsonResult = result as JsonResult;
        var cities = jsonResult!.Value as List<object>;
        cities.Should().NotBeNull();
        cities!.Should().HaveCount(2);
    }

    [Fact]
    public void GetCitiesByState_ReturnsEmptyList_WhenNoCities()
    {
        // Act
        var result = _controller.GetCitiesByState(999);

        // Assert
        result.Should().BeOfType<JsonResult>();
        var jsonResult = result as JsonResult;
        var cities = jsonResult!.Value as List<object>;
        cities.Should().NotBeNull();
        cities!.Should().BeEmpty();
    }

    #endregion

    #region Export Tests

    [Fact]
    public async Task Export_Excel_ReturnsFileResult()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var fileBytes = new byte[] { 1, 2, 3, 4 };
        _mockExportService.Setup(x => x.ExportPatientsToExcel(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
            .ReturnsAsync(fileBytes);

        // Act
        var result = await _controller.Export("excel");

        // Assert
        result.Should().BeOfType<FileResult>();
        var fileResult = result as FileResult;
        fileResult!.ContentType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        fileResult.FileDownloadName.Should().Contain(".xlsx");
    }

    [Fact]
    public async Task Export_CSV_ReturnsFileResult()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var fileBytes = new byte[] { 1, 2, 3, 4 };
        _mockExportService.Setup(x => x.ExportToCsv(It.IsAny<IQueryable<Patient>>(), It.IsAny<string[]>(), It.IsAny<Func<Patient, object[]>>()))
            .ReturnsAsync(fileBytes);

        // Act
        var result = await _controller.Export("csv");

        // Assert
        result.Should().BeOfType<FileResult>();
        var fileResult = result as FileResult;
        fileResult!.ContentType.Should().Be("text/csv");
        fileResult.FileDownloadName.Should().Contain(".csv");
    }

    [Fact]
    public async Task Export_PDF_ReturnsFileResult()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var fileBytes = new byte[] { 1, 2, 3, 4 };
        _mockExportService.Setup(x => x.ExportToPdf(It.IsAny<IQueryable<Patient>>(), It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<Func<Patient, object[]>>()))
            .ReturnsAsync(fileBytes);

        // Act
        var result = await _controller.Export("pdf");

        // Assert
        result.Should().BeOfType<FileResult>();
        var fileResult = result as FileResult;
        fileResult!.ContentType.Should().Be("application/pdf");
        fileResult.FileDownloadName.Should().Contain(".pdf");
    }

    [Fact]
    public async Task Export_InvalidFormat_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.Export("invalid");

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        badRequest!.Value.Should().Be("Invalid export format. Supported formats: excel, csv, pdf");
    }

    [Fact]
    public async Task Export_WithDateFilters_AppliesFilters()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;
        var fileBytes = new byte[] { 1, 2, 3, 4 };

        _mockExportService.Setup(x => x.ExportPatientsToExcel(startDate, endDate))
            .ReturnsAsync(fileBytes);

        // Act
        var result = await _controller.Export("excel", startDate, endDate);

        // Assert
        result.Should().BeOfType<FileResult>();
        _mockExportService.Verify(x => x.ExportPatientsToExcel(startDate, endDate), Times.Once);
    }

    #endregion

    #region MedicalHistory Tests

    [Fact]
    public async Task MedicalHistory_ReturnsView_WhenPatientExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var timeline = new List<object>();
        var frequencyStats = new object();
        var treatmentProgress = new object();

        _mockMedicalHistoryService.Setup(x => x.GetPatientTimeline(patient.PatientId))
            .ReturnsAsync(timeline);
        _mockMedicalHistoryService.Setup(x => x.GetVisitFrequencyStats(patient.PatientId))
            .ReturnsAsync(frequencyStats);
        _mockMedicalHistoryService.Setup(x => x.GetTreatmentProgress(patient.PatientId))
            .ReturnsAsync(treatmentProgress);

        // Act
        var result = await _controller.MedicalHistory(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        _mockMedicalHistoryService.Verify(x => x.GetPatientTimeline(patient.PatientId), Times.Once);
        _mockMedicalHistoryService.Verify(x => x.GetVisitFrequencyStats(patient.PatientId), Times.Once);
        _mockMedicalHistoryService.Verify(x => x.GetTreatmentProgress(patient.PatientId), Times.Once);
    }

    [Fact]
    public async Task MedicalHistory_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Act
        var result = await _controller.MedicalHistory(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Allergies Tests

    [Fact]
    public async Task Allergies_ReturnsView_WithAllergies()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var allergy1 = TestDataBuilder.CreatePatientAllergy(a => a.PatientId = patient.PatientId);
        var allergy2 = TestDataBuilder.CreatePatientAllergy(a => 
        {
            a.PatientAllergyId = 2;
            a.PatientId = patient.PatientId;
        });
        _context.PatientAllergies.AddRange(allergy1, allergy2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Allergies(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<PatientAllergy>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(2);
    }

    [Fact]
    public async Task Allergies_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Act
        var result = await _controller.Allergies(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task CreateAllergy_GET_ReturnsView()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.CreateAllergy(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as PatientAllergy;
        model.Should().NotBeNull();
        model!.PatientId.Should().Be(patient.PatientId);
    }

    [Fact]
    public async Task CreateAllergy_POST_WithValidModel_CreatesAllergy()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var allergy = TestDataBuilder.CreatePatientAllergy(a => 
        {
            a.PatientAllergyId = 0;
            a.PatientId = patient.PatientId;
        });

        // Act
        var result = await _controller.CreateAllergy(patient.PatientId, allergy);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(PatientController.Allergies));

        var createdAllergy = await _context.PatientAllergies.FirstOrDefaultAsync(a => a.PatientId == patient.PatientId);
        createdAllergy.Should().NotBeNull();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task EditAllergy_GET_ReturnsView_WhenAllergyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var allergy = TestDataBuilder.CreatePatientAllergy(a => a.PatientId = patient.PatientId);
        _context.PatientAllergies.Add(allergy);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.EditAllergy(allergy.PatientAllergyId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as PatientAllergy;
        model.Should().NotBeNull();
        model!.PatientAllergyId.Should().Be(allergy.PatientAllergyId);
    }

    [Fact]
    public async Task EditAllergy_POST_WithValidModel_UpdatesAllergy()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var allergy = TestDataBuilder.CreatePatientAllergy(a => a.PatientId = patient.PatientId);
        _context.PatientAllergies.Add(allergy);
        await _context.SaveChangesAsync();

        allergy.AllergenName = "UpdatedAllergen";

        // Act
        var result = await _controller.EditAllergy(allergy.PatientAllergyId, allergy);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var updatedAllergy = await _context.PatientAllergies.FindAsync(allergy.PatientAllergyId);
        updatedAllergy!.AllergenName.Should().Be("UpdatedAllergen");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAllergy_POST_DeactivatesAllergy()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var allergy = TestDataBuilder.CreatePatientAllergy(a => 
        {
            a.PatientId = patient.PatientId;
            a.IsActive = true;
        });
        _context.PatientAllergies.Add(allergy);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DeleteAllergy(allergy.PatientAllergyId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var deletedAllergy = await _context.PatientAllergies.FindAsync(allergy.PatientAllergyId);
        deletedAllergy!.IsActive.Should().BeFalse();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    #region Medications Tests

    [Fact]
    public async Task Medications_ReturnsView_WithMedications()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var medication1 = TestDataBuilder.CreatePatientMedication(m => m.PatientId = patient.PatientId);
        var medication2 = TestDataBuilder.CreatePatientMedication(m => 
        {
            m.PatientMedicationId = 2;
            m.PatientId = patient.PatientId;
        });
        _context.PatientMedications.AddRange(medication1, medication2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Medications(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<PatientMedication>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateMedication_POST_WithValidModel_CreatesMedication()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var medication = TestDataBuilder.CreatePatientMedication(m => 
        {
            m.PatientMedicationId = 0;
            m.PatientId = patient.PatientId;
        });

        // Act
        var result = await _controller.CreateMedication(patient.PatientId, medication);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var createdMedication = await _context.PatientMedications.FirstOrDefaultAsync(m => m.PatientId == patient.PatientId);
        createdMedication.Should().NotBeNull();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task EditMedication_POST_WithValidModel_UpdatesMedication()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var medication = TestDataBuilder.CreatePatientMedication(m => m.PatientId = patient.PatientId);
        _context.PatientMedications.Add(medication);
        await _context.SaveChangesAsync();

        medication.MedicationName = "UpdatedMedication";

        // Act
        var result = await _controller.EditMedication(medication.PatientMedicationId, medication);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var updatedMedication = await _context.PatientMedications.FindAsync(medication.PatientMedicationId);
        updatedMedication!.MedicationName.Should().Be("UpdatedMedication");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteMedication_POST_DeactivatesMedication()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var medication = TestDataBuilder.CreatePatientMedication(m => 
        {
            m.PatientId = patient.PatientId;
            m.IsActive = true;
        });
        _context.PatientMedications.Add(medication);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DeleteMedication(medication.PatientMedicationId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var deletedMedication = await _context.PatientMedications.FindAsync(medication.PatientMedicationId);
        deletedMedication!.IsActive.Should().BeFalse();
        deletedMedication.EndDate.Should().NotBeNull();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    #region FamilyHistory Tests

    [Fact]
    public async Task FamilyHistory_ReturnsView_WithFamilyHistory()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var history1 = TestDataBuilder.CreatePatientFamilyHistory(f => f.PatientId = patient.PatientId);
        var history2 = TestDataBuilder.CreatePatientFamilyHistory(f => 
        {
            f.PatientFamilyHistoryId = 2;
            f.PatientId = patient.PatientId;
        });
        _context.PatientFamilyHistories.AddRange(history1, history2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.FamilyHistory(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<PatientFamilyHistory>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateFamilyHistory_POST_WithValidModel_CreatesFamilyHistory()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var familyHistory = TestDataBuilder.CreatePatientFamilyHistory(f => 
        {
            f.PatientFamilyHistoryId = 0;
            f.PatientId = patient.PatientId;
        });

        // Act
        var result = await _controller.CreateFamilyHistory(patient.PatientId, familyHistory);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var createdHistory = await _context.PatientFamilyHistories.FirstOrDefaultAsync(f => f.PatientId == patient.PatientId);
        createdHistory.Should().NotBeNull();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task EditFamilyHistory_POST_WithValidModel_UpdatesFamilyHistory()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var familyHistory = TestDataBuilder.CreatePatientFamilyHistory(f => f.PatientId = patient.PatientId);
        _context.PatientFamilyHistories.Add(familyHistory);
        await _context.SaveChangesAsync();

        familyHistory.Condition = "UpdatedCondition";

        // Act
        var result = await _controller.EditFamilyHistory(familyHistory.PatientFamilyHistoryId, familyHistory);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var updatedHistory = await _context.PatientFamilyHistories.FindAsync(familyHistory.PatientFamilyHistoryId);
        updatedHistory!.Condition.Should().Be("UpdatedCondition");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteFamilyHistory_POST_DeactivatesFamilyHistory()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var familyHistory = TestDataBuilder.CreatePatientFamilyHistory(f => 
        {
            f.PatientId = patient.PatientId;
            f.IsActive = true;
        });
        _context.PatientFamilyHistories.Add(familyHistory);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DeleteFamilyHistory(familyHistory.PatientFamilyHistoryId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var deletedHistory = await _context.PatientFamilyHistories.FindAsync(familyHistory.PatientFamilyHistoryId);
        deletedHistory!.IsActive.Should().BeFalse();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    public void Dispose()
    {
        _context?.Dispose();
    }
}

