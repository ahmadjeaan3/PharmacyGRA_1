using System.Text.Json;
using PharmacyProjectGRA.Application.DTOs.Intelligence;

namespace PharmacyProjectGRA.Tests;

public sealed class AiServiceHealthDtoTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Deserialize_ReadsSmartBotHealthContract()
    {
        const string json =
            """
            {"status":"ok","medicinesCount":15486,"model":"hybrid-rag"}
            """;

        var health = JsonSerializer.Deserialize<AiServiceHealthDto>(json, WebJson);

        Assert.NotNull(health);
        Assert.Equal("ok", health.Status);
        Assert.Equal(15486, health.MedicinesCount);
        Assert.Equal("hybrid-rag", health.Model);
    }
}
