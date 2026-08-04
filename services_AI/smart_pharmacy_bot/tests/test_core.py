import pandas as pd

from app import (
    PharmacyIndex,
    StockoutPredictionRequest,
    calculate_stockout_prediction,
    classify_safety,
    normalize_text,
    settings,
)


def test_arabic_normalization():
    assert normalize_text("أقراص 500 ملغ") == "اقراص 500 mg"


def test_name_is_not_poison_false_positive():
    result = classify_safety("ما اسم الدواء؟")
    assert result.action == "proceed"


def test_overdose_is_urgent_not_generic_refusal():
    result = classify_safety("أخذت جرعة زائدة بالخطأ")
    assert result.action == "overdose"


def test_stockout_prediction_uses_recent_consumption_and_safety_stock():
    result = calculate_stockout_prediction(
        StockoutPredictionRequest(
            stock_quantity=10,
            quantity_sold=60,
            avg_daily_consumption=2,
            last7_days_sales=14,
            last30_days_sales=60,
            month=8,
        )
    )

    assert result.daysUntilStockout == 5
    assert result.riskLevel == "حرج"
    assert result.recommendedReorderQuantity == 64


def test_stockout_prediction_handles_no_sales_without_division_by_zero():
    result = calculate_stockout_prediction(
        StockoutPredictionRequest(
            stock_quantity=25,
            quantity_sold=0,
            avg_daily_consumption=0,
            last7_days_sales=0,
            last30_days_sales=0,
            month=8,
        )
    )

    assert result.daysUntilStockout == 365
    assert result.riskLevel == "منخفض"
    assert result.recommendedReorderQuantity == 0


def test_alternatives_require_same_ingredient_strength_and_form():
    index = PharmacyIndex(settings, "cpu")
    index.df = pd.DataFrame(
        [
            {
                "medicineName": "Brand A",
                "activeIngredient": "Paracetamol",
                "strength": "500 mg",
                "form": "tablet",
                "package": "20",
                "manufacturer": "Company A",
            },
            {
                "medicineName": "Brand B",
                "activeIngredient": "Paracetamol",
                "strength": "500 mg",
                "form": "tablet",
                "package": "10",
                "manufacturer": "Company B",
            },
            {
                "medicineName": "Brand C",
                "activeIngredient": "Paracetamol",
                "strength": "250 mg",
                "form": "tablet",
                "package": "20",
                "manufacturer": "Company C",
            },
        ]
    )

    result = index.find_alternatives("Brand A", 5)

    assert result.status == "alternatives_found"
    assert [item.medicineName for item in result.alternatives] == ["Brand B"]
    assert result.alternatives[0].matchScore == 1
