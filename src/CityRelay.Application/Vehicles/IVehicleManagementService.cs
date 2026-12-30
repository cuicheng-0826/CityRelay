using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Vehicles;

/// <summary>
/// 车辆基础信息管理服务。
/// </summary>
public interface IVehicleManagementService
{
    Task<long> CreateAsync(
        long ownerUserId,
        CreateVehicleRequest request,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        long ownerUserId,
        long vehicleId,
        UpdateVehicleRequest request,
        CancellationToken cancellationToken = default);

    Task<VehicleDto?> GetByIdAsync(
        long ownerUserId,
        long vehicleId,
        CancellationToken cancellationToken = default);

    Task<VehiclePageDto> GetPageAsync(
        long ownerUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task ChangeStatusAsync(
        long ownerUserId,
        long vehicleId,
        VehicleStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);
}