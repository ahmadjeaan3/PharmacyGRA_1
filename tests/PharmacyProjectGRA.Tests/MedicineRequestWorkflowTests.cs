using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Tests;

public sealed class MedicineRequestWorkflowTests
{
    [Theory]
    [InlineData("Pending", MedicineRequestStatuses.Pending)]
    [InlineData("Seen", MedicineRequestStatuses.Pending)]
    [InlineData("ReadyForPickup", MedicineRequestStatuses.Available)]
    [InlineData("Completed", MedicineRequestStatuses.Completed)]
    [InlineData("OutOfStock", MedicineRequestStatuses.Unavailable)]
    [InlineData("Rejected", MedicineRequestStatuses.Unavailable)]
    [InlineData("Cancelled", MedicineRequestStatuses.Cancelled)]
    public void Normalize_MapsCurrentAndLegacyStatuses(string input, string expected)
    {
        Assert.Equal(expected, MedicineRequestWorkflow.Normalize(input));
    }

    [Theory]
    [InlineData(MedicineRequestStatuses.Pending, MedicineRequestStatuses.Available, true)]
    [InlineData(MedicineRequestStatuses.Pending, MedicineRequestStatuses.Unavailable, true)]
    [InlineData(MedicineRequestStatuses.Pending, MedicineRequestStatuses.Cancelled, true)]
    [InlineData(MedicineRequestStatuses.Available, MedicineRequestStatuses.Cancelled, false)]
    [InlineData(MedicineRequestStatuses.Unavailable, MedicineRequestStatuses.Available, false)]
    public void CanTransition_EnforcesFinalStates(string current, string next, bool expected)
    {
        Assert.Equal(expected, MedicineRequestWorkflow.CanTransition(current, next));
    }

    [Fact]
    public void PharmacyResponse_AcceptsOnlyAvailabilityStatuses()
    {
        Assert.True(MedicineRequestWorkflow.IsPharmacyResponseSupported(MedicineRequestStatuses.Available));
        Assert.True(MedicineRequestWorkflow.IsPharmacyResponseSupported(MedicineRequestStatuses.Unavailable));
        Assert.False(MedicineRequestWorkflow.IsPharmacyResponseSupported(MedicineRequestStatuses.Cancelled));
        Assert.False(MedicineRequestWorkflow.IsPharmacyResponseSupported(MedicineRequestStatuses.Pending));
    }
}
