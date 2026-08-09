using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Application.DTOs.Intelligence;

public sealed record AlternativeMedicineRequest(string MedicineName, int TopN = 5);

public sealed record AlternativeMedicineItemDto(
    string MedicineName,
    string? Composition,
    string? Form,
    string? Size,
    string? Manufacturer,
    decimal? SellingPrice,
    double MatchScore,
    string Reason);

public sealed record AlternativeMedicineResultDto(
    string Status,
    string? SearchedMedicine,
    string? Composition,
    IReadOnlyList<AlternativeMedicineItemDto> Alternatives);

public sealed record StockoutPredictionRequest(
    int StockQuantity,
    int QuantitySold,
    double AvgDailyConsumption,
    int Last7DaysSales,
    int Last30DaysSales,
    int Month);

public sealed record StockoutPredictionDto(
    double DaysUntilStockout,
    string RiskLevel,
    int RecommendedReorderQuantity);

public sealed record AiServiceHealthDto(
    string Status,
    [property: JsonPropertyName("medicines_count")]
    int MedicinesCount,
    string Model);
