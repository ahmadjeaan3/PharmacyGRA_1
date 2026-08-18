using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Api.Contracts.Medicines;
using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.Abstractions.Medicines;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.Features.Medicines;
using PharmacyProjectGRA.Infrastructure.Services;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MedicinesController(
    IMedicineService medicineService,
    IMedicineCatalogImportService catalogImportService,
    MedicineImageImportService medicineImageImportService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<MedicineDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] MedicineQueryRequest request,
        CancellationToken cancellationToken)
    {
        var medicines =
            await medicineService.GetPagedAsync(
                request,
                cancellationToken);

        return Ok(medicines);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MedicineDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var medicine =
            await medicineService.GetByIdAsync(
                id,
                cancellationToken);

        return medicine is null
            ? NotFound()
            : Ok(medicine);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/image")]
    [Produces("image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImage(
        Guid id,
        CancellationToken cancellationToken)
    {
        var image = await medicineImageImportService.GetStoredImageAsync(
            id,
            cancellationToken);

        return image is null
            ? NotFound()
            : File(image.Data, image.ContentType);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(MedicineDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] CreateMedicineRequest request,
        CancellationToken cancellationToken)
    {
        var medicine =
            await medicineService.CreateAsync(
                request.ToCommand(),
                cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = medicine.Id },
            medicine);
    }

    [HttpPut("{id:guid}/localization")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(MedicineDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateLocalization(
        Guid id,
        [FromBody] UpdateMedicineLocalizationRequest request,
        CancellationToken cancellationToken)
    {
        var result =
            await medicineService.UpdateLocalizationAsync(
                id,
                request,
                cancellationToken);

        return Ok(result);
    }

    // رفع صورة الدواء من الإدارة أو الصيدلية
    [HttpPost("{id:guid}/image")]
    [Authorize(Roles = "Admin,Pharmacy")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(
        Guid id,
        [FromForm] UploadMedicineImageRequest request,
        CancellationToken cancellationToken)
    {
        var file = request.File;

        if (file is null || file.Length == 0)
        {
            return BadRequest(new
            {
                error = "Image file is required."
            });
        }

        await using var stream = file.OpenReadStream();

        var result = await medicineImageImportService.UploadImageAsync(
            id,
            stream,
            file.Length,
            file.ContentType,
            cancellationToken);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    [HttpPost("import/syrian-catalog")]
    [Authorize(Roles = "Admin")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [ProducesResponseType(
        typeof(MedicineCatalogImportResultDto),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportSyrianCatalog(
        [FromForm] ImportMedicineCatalogRequest request,
        [FromQuery] bool dryRun,
        CancellationToken cancellationToken)
    {
        if (request.File is null || request.File.Length == 0)
        {
            return BadRequest(new
            {
                error = "Medicine catalog Excel file is required."
            });
        }

        await using var stream =
            request.File.OpenReadStream();

        var result =
            await catalogImportService.ImportAsync(
                GetCurrentUserId(),
                request.File.FileName,
                stream,
                dryRun,
                cancellationToken);

        return Ok(result);
    }

    private Guid GetCurrentUserId()
    {
        var value =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new UnauthorizedAccessException(
                "Authenticated user identifier is missing.");
    }
}
