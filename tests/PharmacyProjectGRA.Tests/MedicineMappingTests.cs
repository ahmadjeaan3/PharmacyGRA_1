using PharmacyProjectGRA.Application.Features.Medicines;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Tests;

public sealed class MedicineMappingTests
{
    [Fact]
    public void ToDto_ExposesStoredImageEndpoint()
    {
        var medicine = new Medicine
        {
            Id = Guid.NewGuid(),
            Name = "Test medicine",
            ImageUrl = "/api/Medicines/test/image"
        };

        var dto = medicine.ToDto();

        Assert.Equal(medicine.ImageUrl, dto.ImageUrl);
    }
}
