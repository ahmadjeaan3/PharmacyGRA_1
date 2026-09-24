import pandas as pd

from app import (
    GeminiService,
    PharmacyIndex,
    StockoutPredictionRequest,
    calculate_stockout_prediction,
    classify_safety,
    extract_json_payload,
    looks_like_symptom_question,
    normalize_text,
    no_context_response,
    settings,
    symptom_guidance_response,
)


class QuotaExceededError(Exception):
    status_code = 429


class UnsupportedRegionError(Exception):
    status_code = 400


class FakeGeminiClient:
    pass


def test_arabic_normalization():
    assert normalize_text("أقراص 500 ملغ") == "اقراص 500 mg"


def test_query_rewrite_only_runs_for_contextual_follow_up():
    history = [{"role": "user", "content": "أخبرني عن Panadol"}]

    assert GeminiService._needs_contextual_rewrite("ما بديله؟", history) is True
    assert GeminiService._needs_contextual_rewrite("ما أعراض الكريب؟", history) is False
    assert GeminiService._needs_contextual_rewrite("ما بديله؟", []) is False


def test_quota_exhaustion_is_not_retried_immediately():
    service = GeminiService(settings, FakeGeminiClient())
    attempts = 0

    def call():
        nonlocal attempts
        attempts += 1
        raise QuotaExceededError("RESOURCE_EXHAUSTED")

    try:
        service._retry(call, "test operation")
    except QuotaExceededError:
        pass
    else:
        raise AssertionError("Quota exhaustion must still propagate to the local fallback")

    assert attempts == 1


def test_non_retryable_gemini_client_error_is_not_retried():
    service = GeminiService(settings, FakeGeminiClient())
    attempts = 0

    def call():
        nonlocal attempts
        attempts += 1
        raise UnsupportedRegionError("User location is not supported")

    try:
        service._retry(call, "test operation")
    except UnsupportedRegionError:
        pass
    else:
        raise AssertionError("A rejected Gemini request must still propagate")

    assert attempts == 1


def test_extract_json_payload_accepts_markdown_fence_and_leading_text():
    fenced = 'Here is the JSON requested:\n```json\n{"search_query":"Panadol 500"}\n```'

    assert extract_json_payload(fenced) == '{"search_query":"Panadol 500"}'


def test_name_is_not_poison_false_positive():
    result = classify_safety("ما اسم الدواء؟")
    assert result.action == "proceed"


def test_overdose_is_urgent_not_generic_refusal():
    result = classify_safety("أخذت جرعة زائدة بالخطأ")
    assert result.action == "overdose"


def test_dialect_overdose_question_is_routed_to_urgent_safety():
    result = classify_safety(
        "ما تأثير شرب الدواء اكتر من العدد الموصوف من قبل الدكتور"
    )
    assert result.action == "overdose"


def test_consultation_request_gets_a_relevant_local_fallback():
    result = no_context_response(
        request_id="test-request",
        session_id="test-session",
        rewritten_query="بدي استشارة طبية",
        started=0.0,
    )

    assert "اكتب ما المشكلة أو الأعراض" in result.answer
    assert result.requires_pharmacist is True


def test_headache_phrase_is_recognized_as_symptom_not_medicine_name():
    assert looks_like_symptom_question("راسي يؤلمني") is True


def test_headache_guidance_asks_for_red_flags_without_prescribing():
    result = symptom_guidance_response(
        question="راسي يؤلمني",
        request_id="test-request",
        session_id="test-session",
        started=0.0,
    )

    assert result.engine == "Symptom Safety Guidance"
    assert result.requires_pharmacist is True
    assert "مفاجئ" in result.answer
    assert "لا تبدأ دواءً جديداً" in result.answer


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
                "arabicName": "براند أ",
                "activeIngredient": "Paracetamol",
                "strength": "500 mg",
                "form": "tablet",
                "package": "20",
                "manufacturer": "Company A",
            },
            {
                "medicineName": "Brand B",
                "arabicName": "براند ب",
                "activeIngredient": "Paracetamol",
                "strength": "500 mg",
                "form": "tablet",
                "package": "10",
                "manufacturer": "Company B",
            },
            {
                "medicineName": "Brand C",
                "arabicName": "براند ج",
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
    assert result.searchedArabicMedicine == "براند أ"
    assert result.strength == "500 mg"
    assert result.dosageForm == "tablet"
    assert result.alternatives[0].matchScore == 1
    assert result.alternatives[0].arabicMedicineName == "براند ب"
    assert result.alternatives[0].activeIngredientMatches is True
    assert result.alternatives[0].strengthMatches is True
    assert result.alternatives[0].dosageFormMatches is True

    arabic_result = index.find_alternatives("براند أ", 5)
    assert [item.medicineName for item in arabic_result.alternatives] == ["Brand B"]
