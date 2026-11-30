using AutoMapper;
using BL.Contracts;
using BL.Contracts.Shipment;
using BL.DTOs;

using BL.Services.Shipment;
using DAL.Models;
using Domains;

namespace BL.Services.Shipment
{
    public class AdminShipmentService : IAdminShipment
    {
        private readonly IRepository<TbShipment> _repo;
        private readonly IMapper _mapper;
        private readonly IUnitOfWork _uow;
        private readonly IShipmentsStatus _shipmentsStatus;

        public AdminShipmentService(
            IRepository<TbShipment> repo,
            IMapper mapper,
            IUnitOfWork uow,
            IShipmentsStatus shipmentsStatus)
        {
            _repo = repo;
            _mapper = mapper;
            _uow = uow;
            _shipmentsStatus = shipmentsStatus;
        }

        // Get all shipments with pagination
        public async Task<PagedResult<ShipmentDTO>> GetAll(
            PaginationParams pagination,
            int? state)
        {
            var paged = await _repo.GetList(
                s => s.CurrentState > 0,
                pagination,
                s => s.Sender,
                s => s.Receiver);

            var shipments = paged.Items;

            // Filter by latest business status, not BaseEntity.CurrentState.
            if (state.HasValue)
            {
                var filtered = new List<TbShipment>();

                foreach (var shipment in shipments)
                {
                    var currentStatus =
                        await _shipmentsStatus.GetCurrentStatus(shipment.Id);

                    if ((int?)currentStatus == state.Value)
                        filtered.Add(shipment);
                }

                shipments = filtered;
            }

            var items = _mapper.Map<List<ShipmentDTO>>(shipments);

            return new PagedResult<ShipmentDTO>(
                items,
                paged.TotalCount,
                paged.PageNumber,
                paged.PageSize);
        }

        // Get shipment details and status history
        public async Task<AdminShipmentDetailsDTO?> GetById(Guid id)
        {
            var shipment = (await _repo.GetList(
                s => s.Id == id && s.CurrentState > 0,
                s => s.Sender,
                s => s.Sender.City,
                s => s.Receiver,
                s => s.Receiver.City,
                s => s.ShipingType,
                s => s.TbShippmentStatuses))
                .FirstOrDefault();

            if (shipment == null)
                return null;

            return new AdminShipmentDetailsDTO
            {
                Shipment = _mapper.Map<ShipmentDTO>(shipment),

                SenderCity = shipment.Sender?.City?.CityEname?.Trim(),

                ReceiverCity = shipment.Receiver?.City?.CityEname?.Trim(),

                ShippingTypeName =
                    shipment.ShipingType?.ShipingTypeEname,

                History = shipment.TbShippmentStatuses
                    .OrderBy(s => s.CreatedDate)
                    .Select(s => new ShipmentHistoryItemDTO
                    {
                        State = s.CurrentState,
                        Date = s.CreatedDate,
                        Notes = s.Notes
                    })
                    .ToList()
            };
        }

        // Dispatcher required by IAdminShipment and your controller
        public async Task ChangeStatus(Guid id, int newState)
        {
            if (!Enum.IsDefined(typeof(ShipmentStatusEnum), newState))
                throw new ArgumentException("Invalid shipment status.");

            switch ((ShipmentStatusEnum)newState)
            {
                case ShipmentStatusEnum.Approved:
                    await ApproveShipment(id);
                    break;

                case ShipmentStatusEnum.ReadyForShip:
                    await ReadyForShip(id);
                    break;

                case ShipmentStatusEnum.Shipped:
                    await ShipShipment(id);
                    break;

                case ShipmentStatusEnum.Delivered:
                    await DeliverShipment(id);
                    break;

                case ShipmentStatusEnum.Returned:
                    await ReturnShipment(id);
                    break;

                default:
                    throw new InvalidOperationException(
                        "This status transition is not supported.");
            }
        }

        // Created -> Approved
        public async Task ApproveShipment(Guid id)
        {
            await ChangeShipmentStatus(
                id,
                ShipmentStatusEnum.Approved,
                ShipmentStatusEnum.Created);
        }

        // Approved -> ReadyForShip
        public async Task ReadyForShip(Guid id)
        {
            await ChangeShipmentStatus(
                id,
                ShipmentStatusEnum.ReadyForShip,
                ShipmentStatusEnum.Approved);
        }

        // ReadyForShip -> Shipped
        public async Task ShipShipment(Guid id)
        {
            await ChangeShipmentStatus(
                id,
                ShipmentStatusEnum.Shipped,
                ShipmentStatusEnum.ReadyForShip);
        }

        // Shipped -> Delivered
        public async Task DeliverShipment(Guid id)
        {
            await ChangeShipmentStatus(
                id,
                ShipmentStatusEnum.Delivered,
                ShipmentStatusEnum.Shipped);
        }

        // Shipped -> Returned
        public async Task ReturnShipment(Guid id)
        {
            await ChangeShipmentStatus(
                id,
                ShipmentStatusEnum.Returned,
                ShipmentStatusEnum.Shipped);
        }

        // Shared implementation for all status transitions
        private async Task ChangeShipmentStatus(
            Guid shipmentId,
            ShipmentStatusEnum newStatus,
            ShipmentStatusEnum expectedStatus)
        {
            if (shipmentId == Guid.Empty)
                throw new ArgumentException("Invalid shipment ID.");

            await _uow.BeginTransactionAsync();

            try
            {
                // Check shipment existence
                var shipment = (await _repo.GetList(
                    s => s.Id == shipmentId && s.CurrentState > 0))
                    .FirstOrDefault();

                if (shipment == null)
                    throw new InvalidOperationException(
                        "Shipment not found.");

                // Get latest status
                var currentStatus =
                    await _shipmentsStatus.GetCurrentStatus(shipmentId);

                if (currentStatus == null)
                    throw new InvalidOperationException(
                        "Shipment has no status history.");

                // Validate transition
                if (currentStatus != expectedStatus)
                    throw new InvalidOperationException(
                        $"Shipment must be {expectedStatus} before changing to {newStatus}.");

                // Add status history
                _shipmentsStatus.Add(new ShipmentStatusDTO
                {
                    ShipmentId = shipmentId,
                    CurrentState = (int)newStatus
                });

                await _uow.CommitAsync();
            }
            catch
            {
                await _uow.RollbackAsync();
                throw;
            }
        }
    }
}