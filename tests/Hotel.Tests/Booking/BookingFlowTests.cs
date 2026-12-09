using System.Security.Claims;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Reservations;
using Hotel.Web.Controllers;
using Hotel.Web.ViewModels.Booking;
using Hotel.Web.ViewModels.Reservations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Tests.Booking;

public sealed class BookingFlowTests
{
    [Fact]
    public async Task CreateAction_PreFillsRoomAndDates()
    {
        FakeRoomService roomService = new();
        roomService.Room = new Room
        {
            Id = 5,
            Number = "201",
            RoomTypeId = 2,
            Status = RoomStatus.Available,
            Floor = 2
        };
        FakeRoomTypeService roomTypeService = new();
        roomTypeService.RoomType = new RoomType
        {
            Id = 2,
            Label = "Suite",
            PricePerNight = 150m,
            Capacity = 2
        };

        BookingController controller = CreateBookingController(
            new FakeReservationService(),
            new FakeCustomerAccountService { CustomerId = 10 },
            roomService,
            roomTypeService,
            new FakeEmailService(),
            new FakePdfService());

        DateOnly checkIn = new(2026, 7, 1);
        DateOnly checkOut = new(2026, 7, 3);

        IActionResult result = await controller.Create(5, checkIn, checkOut);

        ViewResult viewResult = Assert.IsType<ViewResult>(result);
        BookingFormViewModel model = Assert.IsType<BookingFormViewModel>(viewResult.Model);
        Assert.Equal(5, model.RoomId);
        Assert.Equal(checkIn, model.CheckIn);
        Assert.Equal(checkOut, model.CheckOut);
        Assert.Equal("201", model.RoomNumber);
    }

    [Fact]
    public async Task CreateAction_ValidModel_CreatesReservationAndRedirects()
    {
        FakeReservationService reservationService = new();
        reservationService.CreatedReservation = new Reservation
        {
            Id = 42,
            Reference = "RES-20260701-ABC123",
            CustomerId = 10,
            RoomId = 5,
            CheckIn = new DateOnly(2026, 7, 1),
            CheckOut = new DateOnly(2026, 7, 3),
            TotalAmount = 300m,
            Status = ReservationStatus.Pending
        };
        FakeCustomerAccountService customerAccountService = new() { CustomerId = 10 };
        FakeRoomService roomService = new();
        roomService.Room = new Room { Id = 5, Number = "201", RoomTypeId = 2, Status = RoomStatus.Available, Floor = 2 };
        FakeRoomTypeService roomTypeService = new();
        roomTypeService.RoomType = new RoomType { Id = 2, Label = "Suite", PricePerNight = 150m, Capacity = 2 };

        BookingController controller = CreateBookingController(
            reservationService,
            customerAccountService,
            roomService,
            roomTypeService,
            new FakeEmailService(),
            new FakePdfService());
        SetUser(controller, "user-1");

        BookingFormViewModel model = new()
        {
            RoomId = 5,
            CheckIn = new DateOnly(2026, 7, 1),
            CheckOut = new DateOnly(2026, 7, 3)
        };

        IActionResult result = await controller.Create(model);

        RedirectToActionResult redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Confirmation", redirect.ActionName);
        Assert.Equal("RES-20260701-ABC123", redirect.RouteValues?["reference"]);
    }

    [Fact]
    public async Task MyReservations_OtherCustomer_NotVisible()
    {
        FakeReservationService reservationService = new();
        reservationService.PagedResult = new PagedResult<Reservation>(
            new List<Reservation>
            {
                new() { Id = 1, Reference = "RES-20260701-AAA111", CustomerId = 10, RoomId = 5, CheckIn = new DateOnly(2026, 7, 1), CheckOut = new DateOnly(2026, 7, 2), TotalAmount = 100m, Status = ReservationStatus.Confirmed },
                new() { Id = 2, Reference = "RES-20260701-BBB222", CustomerId = 99, RoomId = 6, CheckIn = new DateOnly(2026, 7, 1), CheckOut = new DateOnly(2026, 7, 2), TotalAmount = 120m, Status = ReservationStatus.Confirmed }
            },
            2,
            1,
            20);
        FakeCustomerAccountService customerAccountService = new() { CustomerId = 10 };

        MyReservationsController controller = new(reservationService, customerAccountService);
        SetUser(controller, "user-1");

        IActionResult result = await controller.Index(new MyReservationsViewModel());

        ViewResult viewResult = Assert.IsType<ViewResult>(result);
        MyReservationsViewModel model = Assert.IsType<MyReservationsViewModel>(viewResult.Model);
        Assert.Equal(10, reservationService.LastOptions?.CustomerId);
        Assert.All(model.Items, item => Assert.NotEqual("RES-20260701-BBB222", item.Reference));
        Assert.Single(model.Items);
        Assert.Equal("RES-20260701-AAA111", model.Items[0].Reference);
    }

    [Fact]
    public async Task VoucherDownload_OtherCustomer_ReturnsForbid()
    {
        FakeReservationService reservationService = new();
        reservationService.ReservationByReference = new Reservation
        {
            Id = 7,
            Reference = "RES-20260701-CCC333",
            CustomerId = 99,
            RoomId = 5,
            CheckIn = new DateOnly(2026, 7, 1),
            CheckOut = new DateOnly(2026, 7, 2),
            TotalAmount = 100m,
            Status = ReservationStatus.Confirmed
        };
        FakeCustomerAccountService customerAccountService = new() { CustomerId = 10 };
        FakePdfService pdfService = new();

        VoucherController controller = new(reservationService, customerAccountService, pdfService);
        SetUser(controller, "user-1");

        IActionResult result = await controller.Download("RES-20260701-CCC333");

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task MyReservations_SortByUnknown_SortsById()
    {
        FakeReservationService reservationService = new();
        reservationService.PagedResult = new PagedResult<Reservation>(
            new List<Reservation>
            {
                new() { Id = 2, Reference = "RES-20260701-BBB222", CustomerId = 10, RoomId = 5, CheckIn = new DateOnly(2026, 7, 2), CheckOut = new DateOnly(2026, 7, 3), TotalAmount = 200m, Status = ReservationStatus.Confirmed },
                new() { Id = 1, Reference = "RES-20260701-AAA111", CustomerId = 10, RoomId = 5, CheckIn = new DateOnly(2026, 7, 1), CheckOut = new DateOnly(2026, 7, 2), TotalAmount = 100m, Status = ReservationStatus.Confirmed }
            },
            2,
            1,
            20);
        reservationService.ApplySorting = true;
        FakeCustomerAccountService customerAccountService = new() { CustomerId = 10 };

        MyReservationsController controller = new(reservationService, customerAccountService);
        SetUser(controller, "user-1");

        IActionResult result = await controller.Index(new MyReservationsViewModel { SortBy = "Unknown" });

        ViewResult viewResult = Assert.IsType<ViewResult>(result);
        MyReservationsViewModel model = Assert.IsType<MyReservationsViewModel>(viewResult.Model);
        Assert.Equal("Unknown", reservationService.LastOptions?.SortBy);
        Assert.Equal(1, model.Items[0].Id);
        Assert.Equal(2, model.Items[1].Id);
    }

    private static BookingController CreateBookingController(
        FakeReservationService reservationService,
        FakeCustomerAccountService customerAccountService,
        FakeRoomService roomService,
        FakeRoomTypeService roomTypeService,
        FakeEmailService emailService,
        FakePdfService pdfService)
    {
        BookingController controller = new(
            reservationService,
            customerAccountService,
            roomService,
            roomTypeService,
            emailService,
            pdfService,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<BookingController>.Instance);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controller;
    }

    private static void SetUser(Controller controller, string identityUserId)
    {
        ClaimsPrincipal user = new(new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, identityUserId),
                new Claim(ClaimTypes.Name, identityUserId)
            },
            "TestAuth"));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = user
            }
        };
    }

    private sealed class FakeReservationService : IReservationService
    {
        public Reservation? CreatedReservation { get; set; }

        public Reservation? ReservationByReference { get; set; }

        public PagedResult<Reservation> PagedResult { get; set; } = new(new List<Reservation>(), 0, 1, 20);

        public ReservationListOptions? LastOptions { get; private set; }

        public bool ApplySorting { get; set; }

        public Task<PagedResult<Reservation>> GetPagedAsync(ReservationListOptions options, CancellationToken ct = default)
        {
            LastOptions = options;
            IReadOnlyList<Reservation> items = PagedResult.Items;
            if (options.CustomerId.HasValue)
            {
                items = items.Where(reservation => reservation.CustomerId == options.CustomerId.Value).ToList();
            }

            if (ApplySorting)
            {
                string sortBy = options.SortBy ?? string.Empty;
                items = sortBy switch
                {
                    "Reference" => options.SortDescending ? items.OrderByDescending(reservation => reservation.Reference).ToList() : items.OrderBy(reservation => reservation.Reference).ToList(),
                    "CheckIn" => options.SortDescending ? items.OrderByDescending(reservation => reservation.CheckIn).ToList() : items.OrderBy(reservation => reservation.CheckIn).ToList(),
                    "TotalAmount" => options.SortDescending ? items.OrderByDescending(reservation => reservation.TotalAmount).ToList() : items.OrderBy(reservation => reservation.TotalAmount).ToList(),
                    _ => options.SortDescending ? items.OrderByDescending(reservation => reservation.Id).ToList() : items.OrderBy(reservation => reservation.Id).ToList()
                };
            }

            return Task.FromResult(new PagedResult<Reservation>(items.ToList(), items.Count, options.Page, options.PageSize));
        }

        public Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult<Reservation?>(null);

        public Task<Reservation?> GetByReferenceAsync(string reference, CancellationToken ct = default) => Task.FromResult(ReservationByReference);

        public Task<Reservation> CreateAsync(int customerId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default)
        {
            if (CreatedReservation is null)
            {
                throw new InvalidOperationException("CreatedReservation not configured.");
            }

            return Task.FromResult(CreatedReservation);
        }

        public Task<Reservation> UpdateAsync(int reservationId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Reservation> ConfirmAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Reservation> CancelAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FakeCustomerAccountService : ICustomerAccountService
    {
        public int? CustomerId { get; set; }

        public Task<Hotel.Core.Models.Accounts.RegisterResult> RegisterAsync(Hotel.Core.Models.Accounts.RegisterRequest request, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Hotel.Core.Models.Accounts.CustomerProfile?> GetProfileAsync(string identityUserId, CancellationToken ct = default)
        {
            return Task.FromResult<Hotel.Core.Models.Accounts.CustomerProfile?>(new Hotel.Core.Models.Accounts.CustomerProfile
            {
                CustomerId = CustomerId ?? 0,
                Email = "client@hotelflow.com",
                FirstName = "Test",
                LastName = "Client",
                Phone = "0000000000",
                Address = "Adresse"
            });
        }

        public Task UpdateProfileAsync(string identityUserId, Hotel.Core.Models.Accounts.UpdateProfileRequest request, CancellationToken ct = default) => Task.CompletedTask;

        public Task<int?> GetCustomerIdAsync(string identityUserId, CancellationToken ct = default) => Task.FromResult(CustomerId);
    }

    private sealed class FakeRoomService : IRoomService
    {
        public Room? Room { get; set; }

        public Task<PagedResult<Room>> GetPagedAsync(Hotel.Core.Models.Rooms.RoomListOptions options, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Room?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Room);

        public Task<Room> CreateAsync(Room room, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Room> UpdateAsync(Room room, CancellationToken ct = default) => throw new NotImplementedException();

        public Task DeleteAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FakeRoomTypeService : IRoomTypeService
    {
        public RoomType? RoomType { get; set; }

        public Task<PagedResult<RoomType>> GetPagedAsync(Hotel.Core.Models.Rooms.RoomTypeListOptions options, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<IReadOnlyList<RoomType>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<RoomType>>(new List<RoomType>());

        public Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(RoomType);

        public Task<RoomType> CreateAsync(RoomType roomType, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<RoomType> UpdateAsync(RoomType roomType, CancellationToken ct = default) => throw new NotImplementedException();

        public Task DeleteAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FakeEmailService : IEmailService
    {
        public Task SendAsync(string to, string subject, string body, Hotel.Core.Models.Email.EmailAttachment? attachment = null, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakePdfService : IPdfService
    {
        public Task<byte[]> GenerateReservationVoucherAsync(int reservationId, CancellationToken ct = default) => Task.FromResult(new byte[] { 1, 2, 3 });
    }
}

