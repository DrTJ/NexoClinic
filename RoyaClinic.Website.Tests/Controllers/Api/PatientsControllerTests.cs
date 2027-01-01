using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Api;
using RoyaClinic.Website.Models.Api;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.Api;

public class PatientsControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<ILogger<PatientsController>> _mockLogger;
    private readonly Mock<IWebHostEnvironment> _mockWebHostEnvironment;
    private readonly PatientsController _controller;

    public PatientsControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockLogger = ControllerTestHelpers.CreateMockLogger<PatientsController>();
        _mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        _mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(false);

        _controller = new PatientsController(_context, _mockLogger.Object);

        // Setup HttpContext for accessing RequestServices
        var httpContext = new Mock<HttpContext>();
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider.Setup(x => x.GetService(typeof(IWebHostEnvironment)))
            .Returns(_mockWebHostEnvironment.Object);
        httpContext.Setup(x => x.RequestServices).Returns(serviceProvider.Object);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext.Object
        };
    }

    #region GetPatients Tests

    [Fact]
    public async Task GetPatients_ReturnsOk_WithPatients()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient1 = TestDataBuilder.CreatePatient(p =>
        {
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        var patient2 = TestDataBuilder.CreatePatient(p =>
        {
            p.PatientId = 2;
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        _context.Patients.AddRange(patient1, patient2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetPatients();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<PatientDto>>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetPatients_ReturnsOk_WithSearchFilter()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient1 = TestDataBuilder.CreatePatient(p =>
        {
            p.FirstName = "John";
            p.LastName = "Doe";
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        var patient2 = TestDataBuilder.CreatePatient(p =>
        {
            p.PatientId = 2;
            p.FirstName = "Jane";
            p.LastName = "Smith";
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        _context.Patients.AddRange(patient1, patient2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetPatients("John");

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<PatientDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(1);
        response.Data!.First().FirstName.Should().Be("John");
    }

    [Fact]
    public async Task GetPatients_ReturnsOk_WithPagination()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        for (int i = 1; i <= 25; i++)
        {
            var patient = TestDataBuilder.CreatePatient(p =>
            {
                p.PatientId = i;
                p.FirstName = $"Patient{i}";
                p.GenderId = gender.GenderId;
                p.CityId = city.CityId;
                p.InsuranceId = insurance.InsuranceId;
                p.IsDeleted = false;
            });
            _context.Patients.Add(patient);
        }
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetPatients(null, 1, 10);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<PatientDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(10);
        response.Message.Should().Contain("25");
    }

    [Fact]
    public async Task GetPatients_ExcludesDeletedPatients()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var activePatient = TestDataBuilder.CreatePatient(p =>
        {
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        var deletedPatient = TestDataBuilder.CreatePatient(p =>
        {
            p.PatientId = 2;
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = true;
        });
        _context.Patients.AddRange(activePatient, deletedPatient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetPatients();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<PatientDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(1);
        response.Data!.First().IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task GetPatients_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetPatients();

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetPatient Tests

    [Fact]
    public async Task GetPatient_ReturnsOk_WhenPatientExists()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p =>
        {
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetPatient(patient.PatientId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<PatientDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.PatientId.Should().Be(patient.PatientId);
    }

    [Fact]
    public async Task GetPatient_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Act
        var result = await _controller.GetPatient(999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<PatientDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Patient not found");
    }

    [Fact]
    public async Task GetPatient_ReturnsNotFound_WhenPatientIsDeleted()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p =>
        {
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = true;
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetPatient(patient.PatientId);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task GetPatient_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetPatient(1);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region CreatePatient Tests

    [Fact]
    public async Task CreatePatient_ReturnsCreated_WhenDataIsValid()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var createDto = new CreatePatientDto
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "09123456789",
            Email = "john@test.com",
            DateOfBirth = DateOnly.FromDateTime(DateTime.Today.AddYears(-30)),
            GenderId = gender.GenderId,
            Address = "Test Address",
            CityId = city.CityId,
            InsuranceId = insurance.InsuranceId
        };

        // Act
        var result = await _controller.CreatePatient(createDto);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result as CreatedAtActionResult;
        var response = createdResult!.Value as ApiResponse<PatientDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Patient created successfully");

        var createdPatient = await _context.Patients.FirstOrDefaultAsync(p => p.Phone == createDto.PhoneNumber);
        createdPatient.Should().NotBeNull();
        createdPatient!.FirstName.Should().Be("John");
        createdPatient.PatientCode.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task CreatePatient_ReturnsBadRequest_WhenModelStateIsInvalid()
    {
        // Arrange
        var createDto = new CreatePatientDto();
        _controller.ModelState.AddModelError("FirstName", "First name is required");

        // Act
        var result = await _controller.CreatePatient(createDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as ApiResponse<PatientDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Invalid patient data");
        response.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreatePatient_ReturnsBadRequest_WhenPhoneNumberAlreadyExists()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var existingPatient = TestDataBuilder.CreatePatient(p =>
        {
            p.Phone = "09123456789";
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        _context.Patients.Add(existingPatient);
        await _context.SaveChangesAsync();

        var createDto = new CreatePatientDto
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "09123456789",
            Email = "john@test.com",
            DateOfBirth = DateOnly.FromDateTime(DateTime.Today.AddYears(-30)),
            GenderId = gender.GenderId,
            CityId = city.CityId,
            InsuranceId = insurance.InsuranceId
        };

        // Act
        var result = await _controller.CreatePatient(createDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as ApiResponse<PatientDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Contain("phone number already exists");
    }

    [Fact]
    public async Task CreatePatient_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var createDto = new CreatePatientDto
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "09123456789"
        };

        // Act
        var result = await _controller.CreatePatient(createDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region UpdatePatient Tests

    [Fact]
    public async Task UpdatePatient_ReturnsOk_WhenUpdateIsSuccessful()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p =>
        {
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var updateDto = new UpdatePatientDto
        {
            FirstName = "Updated",
            LastName = "Name",
            PhoneNumber = patient.Phone,
            Email = "updated@test.com",
            DateOfBirth = patient.DateOfBirth,
            GenderId = gender.GenderId,
            CityId = city.CityId,
            InsuranceId = insurance.InsuranceId
        };

        // Act
        var result = await _controller.UpdatePatient(patient.PatientId, updateDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<PatientDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();

        var updatedPatient = await _context.Patients.FindAsync(patient.PatientId);
        updatedPatient.Should().NotBeNull();
        updatedPatient!.FirstName.Should().Be("Updated");
    }

    [Fact]
    public async Task UpdatePatient_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Arrange
        var updateDto = new UpdatePatientDto
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "09123456789"
        };

        // Act
        var result = await _controller.UpdatePatient(999, updateDto);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task UpdatePatient_ReturnsBadRequest_WhenPhoneNumberAlreadyExists()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient1 = TestDataBuilder.CreatePatient(p =>
        {
            p.Phone = "09123456789";
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        var patient2 = TestDataBuilder.CreatePatient(p =>
        {
            p.PatientId = 2;
            p.Phone = "09123456780";
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        _context.Patients.AddRange(patient1, patient2);
        await _context.SaveChangesAsync();

        var updateDto = new UpdatePatientDto
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "09123456789", // Same as patient1
            DateOfBirth = patient2.DateOfBirth,
            GenderId = gender.GenderId,
            CityId = city.CityId,
            InsuranceId = insurance.InsuranceId
        };

        // Act
        var result = await _controller.UpdatePatient(patient2.PatientId, updateDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as ApiResponse<PatientDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Contain("phone number already exists");
    }

    [Fact]
    public async Task UpdatePatient_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var updateDto = new UpdatePatientDto
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "09123456789"
        };

        // Act
        var result = await _controller.UpdatePatient(1, updateDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region DeletePatient Tests

    [Fact]
    public async Task DeletePatient_ReturnsOk_WhenDeletionIsSuccessful()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p =>
        {
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = false;
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DeletePatient(patient.PatientId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Patient deleted successfully");

        var deletedPatient = await _context.Patients.FindAsync(patient.PatientId);
        deletedPatient.Should().NotBeNull();
        deletedPatient!.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeletePatient_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Act
        var result = await _controller.DeletePatient(999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task DeletePatient_ReturnsNotFound_WhenPatientIsAlreadyDeleted()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary Insurance",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);

        _context.Genders.Add(gender);
        _context.States.Add(state);
        _context.Cities.Add(city);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p =>
        {
            p.GenderId = gender.GenderId;
            p.CityId = city.CityId;
            p.InsuranceId = insurance.InsuranceId;
            p.IsDeleted = true;
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DeletePatient(patient.PatientId);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task DeletePatient_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.DeletePatient(1);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    public void Dispose()
    {
        _context?.Dispose();
    }
}

