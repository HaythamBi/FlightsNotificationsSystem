using FlightNotificationSystem.AlertManagement.API.Entities;
using FlightNotificationSystem.AlertManagement.API.Repositories;
using FlightNotificationSystem.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace FlightNotificationSystem.AlertManagement.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public sealed class AlertController(IAlertRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAlerts(CancellationToken cancellationToken) =>
        Ok((await repository.GetAlertsAsync(cancellationToken)).Select(ToDto));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAlert(int id, CancellationToken cancellationToken)
    {
        var alert = await repository.GetAlertByIdAsync(id, cancellationToken);
        return alert is null ? NotFound() : Ok(ToDto(alert));
    }

    [HttpPost]
    public async Task<IActionResult> CreateAlert(AlertRequest request, CancellationToken cancellationToken)
    {
        if (decimal.Round(request.TargetPrice, 2) != request.TargetPrice)
            return BadRequest("TargetPrice must have at most two decimal places.");
        if (!await repository.UserExistsAsync(request.UserId, cancellationToken))
            return BadRequest("Unknown user ID.");

        var alert = new Alert
        {
            UserId = request.UserId,
            FlightNumber = request.FlightNumber.Trim().ToUpperInvariant(),
            TargetPrice = request.TargetPrice,
            AlertDate = DateTimeOffset.UtcNow
        };

        await repository.AddAlertAsync(alert, cancellationToken);
        return CreatedAtAction(nameof(GetAlert), new { id = alert.Id }, ToDto(alert));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAlert(int id, AlertRequest request, CancellationToken cancellationToken)
    {
        var alert = await repository.GetAlertByIdAsync(id, cancellationToken);
        if (alert is null)
            return NotFound();
        if (decimal.Round(request.TargetPrice, 2) != request.TargetPrice)
            return BadRequest("TargetPrice must have at most two decimal places.");
        if (!await repository.UserExistsAsync(request.UserId, cancellationToken))
            return BadRequest("Unknown user ID.");

        var flightNumber = request.FlightNumber.Trim().ToUpperInvariant();
        if (alert.FlightNumber != flightNumber || alert.TargetPrice != request.TargetPrice ||
            alert.UserId != request.UserId)
            alert.IsTargetReached = false;

        alert.UserId = request.UserId;
        alert.FlightNumber = flightNumber;
        alert.TargetPrice = request.TargetPrice;
        await repository.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAlert(int id, CancellationToken cancellationToken)
    {
        await repository.DeleteAlertAsync(id, cancellationToken);
        return NoContent();
    }

    private static AlertDto ToDto(Alert alert) =>
        new(alert.Id, alert.UserId, alert.FlightNumber, alert.TargetPrice, alert.AlertDate, alert.IsTargetReached);
}
