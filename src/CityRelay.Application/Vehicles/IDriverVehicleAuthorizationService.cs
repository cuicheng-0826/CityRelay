namespace CityRelay.Application.Vehicles;

public interface IDriverVehicleAuthorizationService
{
    Task<long> GrantAsync(
        long driverId,
        long vehicleId,
        byte authorizationType,
        long authorizedByUserId,
        DateTime startAt,
        DateTime? endAt,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        long driverVehicleId,
        long operatorUserId,
        string? reason,
        CancellationToken cancellationToken = default);
}