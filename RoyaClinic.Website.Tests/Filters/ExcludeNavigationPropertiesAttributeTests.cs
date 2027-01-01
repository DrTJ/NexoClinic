using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Filters;
using System.Collections.Generic;
using Xunit;

namespace RoyaClinic.Website.Tests.Filters;

public class ExcludeNavigationPropertiesAttributeTests
{
    [Fact]
    public void OnActionExecuting_RemovesNavigationProperties_FromDALModel()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        // Add some regular properties
        modelState.AddModelError("PatientId", "Error");
        modelState.AddModelError("FirstName", "Error");
        
        // Add navigation properties (these should be removed)
        modelState.AddModelError("Gender", "Error");
        modelState.AddModelError("City", "Error");
        modelState.AddModelError("Appointments", "Error");

        var actionArguments = new Dictionary<string, object?>
        {
            { "patient", new Patient { PatientId = 1, FirstName = "Test" } }
        };

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert
        modelState.ContainsKey("PatientId").Should().BeTrue();
        modelState.ContainsKey("FirstName").Should().BeTrue();
        modelState.ContainsKey("Gender").Should().BeFalse("Navigation properties should be removed");
        modelState.ContainsKey("City").Should().BeFalse("Navigation properties should be removed");
        modelState.ContainsKey("Appointments").Should().BeFalse("Navigation properties should be removed");
    }

    [Fact]
    public void OnActionExecuting_DoesNotRemoveProperties_FromNonDALModel()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        // Add properties for a ViewModel (not in DAL.Models namespace)
        modelState.AddModelError("SomeProperty", "Error");
        modelState.AddModelError("AnotherProperty", "Error");

        var viewModel = new TestViewModel { SomeProperty = "Test" };
        var actionArguments = new Dictionary<string, object?>
        {
            { "viewModel", viewModel }
        };

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert
        modelState.ContainsKey("SomeProperty").Should().BeTrue();
        modelState.ContainsKey("AnotherProperty").Should().BeTrue();
    }

    [Fact]
    public void OnActionExecuting_HandlesNullModelValue()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        modelState.AddModelError("SomeProperty", "Error");

        var actionArguments = new Dictionary<string, object?>
        {
            { "patient", null }
        };

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert - Should not throw and should not affect ModelState
        modelState.ContainsKey("SomeProperty").Should().BeTrue();
    }

    [Fact]
    public void OnActionExecuting_HandlesEmptyActionArguments()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        var actionArguments = new Dictionary<string, object?>();

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert - Should not throw
        modelState.Should().NotBeNull();
    }

    [Fact]
    public void OnActionExecuting_HandlesMultipleModels()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        // Add navigation properties for Patient
        modelState.AddModelError("Gender", "Error");
        modelState.AddModelError("City", "Error");
        
        // Add navigation properties for Appointment
        modelState.AddModelError("Patient", "Error");
        modelState.AddModelError("Service", "Error");

        var actionArguments = new Dictionary<string, object?>
        {
            { "patient", new Patient { PatientId = 1 } },
            { "appointment", new Appointment { AppointmentId = 1 } }
        };

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert - All navigation properties should be removed
        modelState.ContainsKey("Gender").Should().BeFalse();
        modelState.ContainsKey("City").Should().BeFalse();
        modelState.ContainsKey("Patient").Should().BeFalse();
        modelState.ContainsKey("Service").Should().BeFalse();
    }

    [Fact]
    public void OnActionExecuting_DoesNotRemoveNonVirtualProperties()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        // Regular properties (not virtual) should not be removed
        modelState.AddModelError("PatientId", "Error");
        modelState.AddModelError("FirstName", "Error");
        modelState.AddModelError("LastName", "Error");

        var actionArguments = new Dictionary<string, object?>
        {
            { "patient", new Patient { PatientId = 1 } }
        };

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert
        modelState.ContainsKey("PatientId").Should().BeTrue();
        modelState.ContainsKey("FirstName").Should().BeTrue();
        modelState.ContainsKey("LastName").Should().BeTrue();
    }

    [Fact]
    public void OnActionExecuting_DoesNotRemoveStringProperties()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        // String properties should not be removed even if virtual
        modelState.AddModelError("FirstName", "Error");
        modelState.AddModelError("LastName", "Error");

        var actionArguments = new Dictionary<string, object?>
        {
            { "patient", new Patient { PatientId = 1 } }
        };

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert
        modelState.ContainsKey("FirstName").Should().BeTrue();
        modelState.ContainsKey("LastName").Should().BeTrue();
    }

    [Fact]
    public void OnActionExecuting_CachesNavigationPropertyLookups()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState1 = new ModelStateDictionary();
        var modelState2 = new ModelStateDictionary();
        
        modelState1.AddModelError("Gender", "Error");
        modelState2.AddModelError("Gender", "Error");

        var actionArguments1 = new Dictionary<string, object?>
        {
            { "patient", new Patient { PatientId = 1 } }
        };

        var actionArguments2 = new Dictionary<string, object?>
        {
            { "patient", new Patient { PatientId = 2 } }
        };

        var context1 = CreateActionExecutingContext(actionArguments1, modelState1);
        var context2 = CreateActionExecutingContext(actionArguments2, modelState2);

        // Act - Call filter twice with same type
        filter.OnActionExecuting(context1);
        filter.OnActionExecuting(context2);

        // Assert - Both should remove navigation properties (cache should work)
        modelState1.ContainsKey("Gender").Should().BeFalse();
        modelState2.ContainsKey("Gender").Should().BeFalse();
    }

    [Fact]
    public void OnActionExecuting_HandlesModelWithoutNavigationProperties()
    {
        // Arrange
        var filter = new ExcludeNavigationPropertiesAttribute();
        var modelState = new ModelStateDictionary();
        
        modelState.AddModelError("SomeProperty", "Error");

        // Use a simple type without navigation properties
        var actionArguments = new Dictionary<string, object?>
        {
            { "id", 123 }
        };

        var context = CreateActionExecutingContext(actionArguments, modelState);

        // Act
        filter.OnActionExecuting(context);

        // Assert - Should not throw
        modelState.ContainsKey("SomeProperty").Should().BeTrue();
    }

    private static ActionExecutingContext CreateActionExecutingContext(
        Dictionary<string, object?> actionArguments,
        ModelStateDictionary modelState)
    {
        var httpContext = new Mock<Microsoft.AspNetCore.Http.HttpContext>().Object;
        var routeData = new Microsoft.AspNetCore.Routing.RouteData();
        
        var actionContext = new ActionContext
        {
            HttpContext = httpContext,
            RouteData = routeData,
            ModelState = modelState
        };

        // Create a simple controller instance
        var controller = new TestController();

        return new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            actionArguments,
            controller);
    }

    // Simple test controller class
    private class TestController : Controller
    {
    }

    // Test ViewModel class (not in DAL.Models namespace)
    private class TestViewModel
    {
        public string? SomeProperty { get; set; }
    }
}

