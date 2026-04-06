using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.Abstractions.Medicines;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.Features.Medicines;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MedicinesController(IMedicineService medicineService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<MedicineDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] MedicineQueryRequest request, CancellationToken cancellationToken)
    {
        var medicines = await medicineService.GetPagedAsync(request, cancellationToken);
        return Ok(medicines);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MedicineDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var medicine = await medicineService.GetByIdAsync(id, cancellationToken);
        return medicine is null ? NotFound() : Ok(medicine);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Pharmacy")]
    [ProducesResponseType(typeof(MedicineDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateMedicineRequest request, CancellationToken cancellationToken)
    {
        var medicine = await medicineService.CreateAsync(request.ToCommand(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = medicine.Id }, medicine);
    }
}
