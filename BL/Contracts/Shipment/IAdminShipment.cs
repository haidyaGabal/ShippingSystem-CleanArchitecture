using BL.DTOs;

using DAL.Models;

namespace BL.Contracts.Shipment
{
    public interface IAdminShipment
    {
        Task<PagedResult<ShipmentDTO>> GetAll(
            PaginationParams pagination,
            int? state);

        Task<AdminShipmentDetailsDTO?> GetById(Guid id);

        Task ChangeStatus(Guid id, int newState);

        Task ApproveShipment(Guid id);

        Task ReadyForShip(Guid id);

        Task ShipShipment(Guid id);

        Task DeliverShipment(Guid id);

        Task ReturnShipment(Guid id);
    }
}