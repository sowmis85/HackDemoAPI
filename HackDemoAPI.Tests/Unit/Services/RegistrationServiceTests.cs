namespace HackDemoAPI.Tests.Unit.Services;

using HackDemoAPI.Application.Interfaces;
using HackDemoAPI.Application.Interfaces.IRepository;
using HackDemoAPI.Application.Interfaces.IService;
using HackDemoAPI.Application.Interfaces.Repositories;
using HackDemoAPI.Application.Interfaces.Services;
using HackDemoAPI.Application.Services;
using HackDemoAPI.Application.DTO.Requests;
using HackDemoAPI.Application.DTO.Responses;
using HackDemoAPI.Application.Exceptions;
using HackDemoAPI.Domain.Entities;
using HackDemoAPI.Common;
using Moq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
/// <summary>
/// Unit tests for RegistrationService
/// </summary>
public class RegistrationServiceTests
{
    private Mock<IRegistrationRepository>? _mockRegistrationRepository;
    private Mock<IEventRepository>? _mockEventRepository;
    private IRegistrationService? _registrationService;
    private Mock<IWorkflowRepository>? _mockWorkflowRepository;
    private Mock<ISeatService>? _mockSeatService;
    private Mock<IDurableFunctionClient>? _mockDurableFunctionClient;
    private CancellationToken _cancellationToken;

    [TestInitialize]
    public void TestInitialize()
    {
        _mockRegistrationRepository = new Mock<IRegistrationRepository>();
        _mockEventRepository = new Mock<IEventRepository>();
        _mockWorkflowRepository = new Mock<IWorkflowRepository>();
        _mockSeatService = new Mock<ISeatService>();
        _mockDurableFunctionClient = new Mock<IDurableFunctionClient>();
        _registrationService = new RegistrationService(
            _mockRegistrationRepository.Object,
            _mockEventRepository.Object,
            _mockWorkflowRepository.Object,
            _mockSeatService.Object,
            _mockDurableFunctionClient.Object);
        _cancellationToken = CancellationToken.None;
    }

    [TestMethod]
    public void Constructor_ShouldNotThrow()
    {
        // Arrange & Act
        var service = new RegistrationService(
            _mockRegistrationRepository!.Object,
            _mockEventRepository!.Object,
            _mockWorkflowRepository!.Object,
            _mockSeatService!.Object,
            _mockDurableFunctionClient!.Object);

        // Assert
        Assert.IsNotNull(service);
    }

    #region Register Tests

    [TestMethod]
    public async Task RegisterAsync_WithValidRequest_ShouldCreateRegistrationSuccessfully()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        var eventEntity = new Event
        {
            EventId = eventId,
            Title = "Tech Conference",
            Status = EventStatus.Published.ToString(),
            Capacity = 100,
            AvailableSeats = 50
        };

        _mockEventRepository!.Setup(x =>
            x.GetByIdAsync(eventId, _cancellationToken))
            .ReturnsAsync(eventEntity);

        _mockRegistrationRepository!.Setup(x =>
            x.GetByEmailAndEventAsync(registrationRequest.AttendeeEmail, eventId, _cancellationToken))
            .ReturnsAsync((Registration)null!);

        _mockRegistrationRepository.Setup(x =>
            x.CreateAsync(It.IsAny<Registration>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        _mockWorkflowRepository!.Setup(x =>
            x.CreateAsync(It.IsAny<WorkflowInstance>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        var durableResponse = new DurableInstanceStatusResponse
        {
            StatusQueryGetUri = "http://status-uri",
            TerminatePostUri = "http://terminate-uri"
        };

        _mockDurableFunctionClient!.Setup(x =>
            x.StartRegistrationOrchestratorAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                _cancellationToken))
            .ReturnsAsync(durableResponse);

        // Act
        var result = await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(eventId, result.EventId);
        Assert.AreEqual(registrationRequest.AttendeeName, result.AttendeeName);
        Assert.AreEqual(registrationRequest.AttendeeEmail, result.AttendeeEmail);
        Assert.AreEqual(registrationRequest.Quantity, result.Quantity);
        Assert.AreEqual("In Progress", result.Status);

        _mockEventRepository.Verify(x =>
            x.GetByIdAsync(eventId, _cancellationToken), Times.Once);
        _mockRegistrationRepository.Verify(x =>
            x.CreateAsync(It.IsAny<Registration>(), _cancellationToken), Times.Once);
        _mockWorkflowRepository.Verify(x =>
            x.CreateAsync(It.IsAny<WorkflowInstance>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task RegisterAsync_WithNullEventId_ShouldThrowValidationException()
    {
        // Arrange
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(null!, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.EventIdRequired));
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithNullAttendeeName_ShouldThrowValidationException()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = null!,
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.AttendeeNameRequired));
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithNullAttendeeEmail_ShouldThrowValidationException()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = null!,
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.AttendeeEmailRequired));
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithInvalidEmail_ShouldThrowValidationException()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "invalid-email",
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.InvalidEmail));
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithZeroQuantity_ShouldThrowValidationException()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 0,
            CreatedBy = "admin@example.com"
        };

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.InvalidQuantity));
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithNegativeQuantity_ShouldThrowValidationException()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = -5,
            CreatedBy = "admin@example.com"
        };

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.InvalidQuantity));
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithNonExistentEvent_ShouldThrowNotFoundException()
    {
        // Arrange
        string eventId = "EVT999";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        _mockEventRepository!.Setup(x =>
            x.GetByIdAsync(eventId, _cancellationToken))
            .ReturnsAsync((Event)null!);

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("NotFoundException should have been thrown");
        }
        catch (NotFoundException)
        {
            // Expected exception
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithUnpublishedEvent_ShouldThrowValidationException()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        var eventEntity = new Event
        {
            EventId = eventId,
            Title = "Tech Conference",
            Status = EventStatus.Draft.ToString(),
            Capacity = 100,
            AvailableSeats = 50
        };

        _mockEventRepository!.Setup(x =>
            x.GetByIdAsync(eventId, _cancellationToken))
            .ReturnsAsync(eventEntity);

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.EventNotOpenForRegistration));
        }
    }

    [TestMethod]
    public async Task RegisterAsync_WithDuplicateRegistration_ShouldThrowValidationException()
    {
        // Arrange
        string eventId = "EVT001";
        var registrationRequest = new EventRegistrationRequest
        {
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            CreatedBy = "admin@example.com"
        };

        var eventEntity = new Event
        {
            EventId = eventId,
            Title = "Tech Conference",
            Status = EventStatus.Published.ToString(),
            Capacity = 100,
            AvailableSeats = 50
        };

        var existingRegistration = new Registration
        {
            RegistrationId = "REG001",
            EventId = eventId,
            AttendeeEmail = registrationRequest.AttendeeEmail
        };

        _mockEventRepository!.Setup(x =>
            x.GetByIdAsync(eventId, _cancellationToken))
            .ReturnsAsync(eventEntity);

        _mockRegistrationRepository!.Setup(x =>
            x.GetByEmailAndEventAsync(registrationRequest.AttendeeEmail, eventId, _cancellationToken))
            .ReturnsAsync(existingRegistration);

        // Act & Assert
        try
        {
            await _registrationService!.RegisterAsync(eventId, registrationRequest, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.AlreadyRegisteredForEvent));
        }
    }

    #endregion

    #region GetById Tests

    [TestMethod]
    public async Task GetByIdAsync_WithValidRegistrationId_ShouldReturnRegistration()
    {
        // Arrange
        string registrationId = "REG001";
        var registration = new Registration
        {
            RegistrationId = registrationId,
            EventId = "EVT001",
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            WorkflowInstanceId = "WF001",
            Status = "Confirmed",
            CreatedOn = DateTime.UtcNow
        };

        _mockRegistrationRepository!.Setup(x =>
            x.GetByIdAsync(registrationId, _cancellationToken))
            .ReturnsAsync(registration);

        // Act
        var result = await _registrationService!.GetByIdAsync(registrationId, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(registrationId, result.RegistrationId);
        Assert.AreEqual(registration.EventId, result.EventId);
        Assert.AreEqual(registration.AttendeeName, result.AttendeeName);
        Assert.AreEqual(registration.AttendeeEmail, result.AttendeeEmail);
        Assert.AreEqual(registration.Quantity, result.Quantity);

        _mockRegistrationRepository.Verify(x =>
            x.GetByIdAsync(registrationId, _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task GetByIdAsync_WithNonExistentRegistration_ShouldThrowValidationException()
    {
        // Arrange
        string registrationId = "REG999";

        _mockRegistrationRepository!.Setup(x =>
            x.GetByIdAsync(registrationId, _cancellationToken))
            .ReturnsAsync((Registration)null!);

        // Act & Assert
        try
        {
            await _registrationService!.GetByIdAsync(registrationId, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.RegistrationNotFound));
        }
    }

    #endregion

    #region CancelRegistration Tests

    [TestMethod]
    public async Task CancelEventRegisterAsync_WithValidRegistration_ShouldCancelSuccessfully()
    {
        // Arrange
        string registrationId = "REG001";
        var registration = new Registration
        {
            RegistrationId = registrationId,
            EventId = "EVT001",
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            WorkflowInstanceId = "WF001",
            Status = RegistrationStatus.Confirmed.ToString(),
            CreatedOn = DateTime.UtcNow
        };

        _mockRegistrationRepository!.Setup(x =>
            x.GetByIdAsync(registrationId, _cancellationToken))
            .ReturnsAsync(registration);

        _mockSeatService!.Setup(x =>
            x.ReleaseAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<SeatRequest>(),
                _cancellationToken))
            .ReturnsAsync(new SeatReservationResponse
            {
                EventId = "EVT001",
                ReservedSeats = 2,
                AvailableSeats = 48,
                Status = "Released",
                IsDuplicateRequest = false
            });

        _mockRegistrationRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<Registration>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _registrationService!.CancelEventRegisterAsync(registrationId, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(registrationId, result.RegistrationId);
        Assert.AreEqual(RegistrationStatus.Cancelled.ToString(), result.Status);
        Assert.AreEqual(RegValidation.RegistrationCancelledSuccessfully, result.Message);

        _mockRegistrationRepository.Verify(x =>
            x.GetByIdAsync(registrationId, _cancellationToken), Times.Once);
        _mockSeatService.Verify(x =>
            x.ReleaseAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<SeatRequest>(),
                _cancellationToken), Times.Once);
        _mockRegistrationRepository.Verify(x =>
            x.UpdateAsync(It.IsAny<Registration>(), _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task CancelEventRegisterAsync_WithNonExistentRegistration_ShouldThrowValidationException()
    {
        // Arrange
        string registrationId = "REG999";

        _mockRegistrationRepository!.Setup(x =>
            x.GetByIdAsync(registrationId, _cancellationToken))
            .ReturnsAsync((Registration)null!);

        // Act & Assert
        try
        {
            await _registrationService!.CancelEventRegisterAsync(registrationId, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.RegistrationNotFound));
        }
    }

    [TestMethod]
    public async Task CancelEventRegisterAsync_WithAlreadyCancelledRegistration_ShouldThrowValidationException()
    {
        // Arrange
        string registrationId = "REG001";
        var registration = new Registration
        {
            RegistrationId = registrationId,
            EventId = "EVT001",
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            WorkflowInstanceId = "WF001",
            Status = RegistrationStatus.Cancelled.ToString(),
            CreatedOn = DateTime.UtcNow
        };

        _mockRegistrationRepository!.Setup(x =>
            x.GetByIdAsync(registrationId, _cancellationToken))
            .ReturnsAsync(registration);

        // Act & Assert
        try
        {
            await _registrationService!.CancelEventRegisterAsync(registrationId, _cancellationToken);
            Assert.Fail("ValidationException should have been thrown");
        }
        catch (ValidationException ex)
        {
            Assert.IsTrue(ex.Message.Contains(RegValidation.RegistrationAlreadyCancelled));
        }
    }

    [TestMethod]
    public async Task CancelEventRegisterAsync_ShouldCallSeatServiceRelease()
    {
        // Arrange
        string registrationId = "REG001";
        var registration = new Registration
        {
            RegistrationId = registrationId,
            EventId = "EVT001",
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            WorkflowInstanceId = "WF001",
            Status = RegistrationStatus.Confirmed.ToString(),
            CreatedOn = DateTime.UtcNow
        };

        _mockRegistrationRepository!.Setup(x =>
            x.GetByIdAsync(registrationId, _cancellationToken))
            .ReturnsAsync(registration);

        _mockSeatService!.Setup(x =>
            x.ReleaseAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<SeatRequest>(),
                _cancellationToken))
            .ReturnsAsync(new SeatReservationResponse
            {
                EventId = "EVT001",
                ReservedSeats = 2,
                AvailableSeats = 48,
                Status = "Released",
                IsDuplicateRequest = false
            });

        _mockRegistrationRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<Registration>(), _cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _registrationService!.CancelEventRegisterAsync(registrationId, _cancellationToken);

        // Assert
        _mockSeatService.Verify(x =>
            x.ReleaseAsync(
                registration.EventId,
                It.IsAny<string>(),
                It.IsAny<SeatRequest>(),
                _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task CancelEventRegisterAsync_ShouldUpdateRegistrationStatus()
    {
        // Arrange
        string registrationId = "REG001";
        var registration = new Registration
        {
            RegistrationId = registrationId,
            EventId = "EVT001",
            AttendeeName = "John Doe",
            AttendeeEmail = "john@example.com",
            Quantity = 2,
            WorkflowInstanceId = "WF001",
            Status = RegistrationStatus.Confirmed.ToString(),
            CreatedOn = DateTime.UtcNow
        };

        Registration capturedRegistration = null!;

        _mockRegistrationRepository!.Setup(x =>
            x.GetByIdAsync(registrationId, _cancellationToken))
            .ReturnsAsync(registration);

        _mockSeatService!.Setup(x =>
            x.ReleaseAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<SeatRequest>(),
                _cancellationToken))
            .ReturnsAsync(new SeatReservationResponse
            {
                EventId = "EVT001",
                ReservedSeats = 2,
                AvailableSeats = 48,
                Status = "Released",
                IsDuplicateRequest = false
            });

        _mockRegistrationRepository.Setup(x =>
            x.UpdateAsync(It.IsAny<Registration>(), _cancellationToken))
            .Callback<Registration, CancellationToken>((reg, ct) => capturedRegistration = reg)
            .Returns(Task.CompletedTask);

        // Act
        await _registrationService!.CancelEventRegisterAsync(registrationId, _cancellationToken);

        // Assert
        Assert.IsNotNull(capturedRegistration);
        Assert.AreEqual(RegistrationStatus.Cancelled.ToString(), capturedRegistration.Status);
    }

    #endregion

    #region GetRegistrationsByUserId Tests

    [TestMethod]
    public async Task GetRegistrationsByUserIdAsync_ShouldReturnUserRegistrations()
    {
        // Arrange
        string userId = "USER001";
        var userRegistrations = new List<UserEventRegisResponse>
        {
            new UserEventRegisResponse
            {
                RegistrationId = "REG001",
                EventId = "EVT001",
                EventName = "Tech Conference",
                AttendeeName = "John Doe",                
                Status = "Confirmed"
            },
            new UserEventRegisResponse
            {
                RegistrationId = "REG002",
                EventId = "EVT002",
                EventName = "Web Summit",
                AttendeeName = "John Doe",                
                Status = "Pending"
            }
        };

        _mockRegistrationRepository!.Setup(x =>
            x.GetRegistrationsByUserIdAsync(userId, _cancellationToken))
            .ReturnsAsync(userRegistrations);

        // Act
        var result = await _registrationService!.GetRegistrationsByUserIdAsync(userId, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        var resultList = result.ToList();
        Assert.AreEqual(2, resultList.Count);
        Assert.AreEqual("REG001", resultList[0].RegistrationId);
        Assert.AreEqual("REG002", resultList[1].RegistrationId);

        _mockRegistrationRepository.Verify(x =>
            x.GetRegistrationsByUserIdAsync(userId, _cancellationToken), Times.Once);
    }

    [TestMethod]
    public async Task GetRegistrationsByUserIdAsync_WithNoRegistrations_ShouldReturnEmptyList()
    {
        // Arrange
        string userId = "USER999";

        _mockRegistrationRepository!.Setup(x =>
            x.GetRegistrationsByUserIdAsync(userId, _cancellationToken))
            .ReturnsAsync(new List<UserEventRegisResponse>());

        // Act
        var result = await _registrationService!.GetRegistrationsByUserIdAsync(userId, _cancellationToken);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.ToList().Count);

        _mockRegistrationRepository.Verify(x =>
            x.GetRegistrationsByUserIdAsync(userId, _cancellationToken), Times.Once);
    }

    #endregion
}
