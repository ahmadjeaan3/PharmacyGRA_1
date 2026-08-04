from app import name_match_score, normalize_arabic_name, parse_license_fields, to_western_digits

# Simulated OCR output for a license similar to the sample provided:
# name "نسرين الباش", parent "ناصر", born in حلب in 1997,
# registered in سجل الصيادلة رقم 39 بتاريخ 2022/3/6.
SAMPLE_OCR_TEXT = (
    "ترخيص بمزاولة مهنة الصيدلة في الجمهورية العربية السورية وزارة الصحة "
    "بناء على المرسوم التشريعي رقم ١٢ الصادر في ١٩٧٠/١/٧ وتعديلاته "
    "ترخص نسرين الباش بنت ناصر المولودة في حلب عام ١٩٩٧ والمسجلة في سجل الصيادلة "
    "رقم ٣٩ وتاريخ ٢٠٢٢/٣/٦ بمزاولة عملها في الجمهورية العربية السورية "
    "ضمن أحكام القوانين النافذة"
)


def test_digit_conversion():
    assert to_western_digits("٢٠٢٢/٣/٦") == "2022/3/6"


def test_arabic_name_normalization_ignores_diacritics_and_letter_variants():
    assert normalize_arabic_name("نَسرين الباش") == normalize_arabic_name("نسرين الباش")
    assert normalize_arabic_name("أحمد") == normalize_arabic_name("احمد")


def test_parse_license_fields_extracts_name_and_registry_info():
    fields = parse_license_fields(SAMPLE_OCR_TEXT)
    assert fields["full_name"] == "نسرين الباش"
    assert fields["parent_name"] == "ناصر"
    assert fields["birth_place"] == "حلب"
    assert fields["birth_year"] == "1997"
    assert fields["registry_number"] == "39"
    assert fields["registry_date"] == "2022/3/6"
    assert fields["decree_number"] == "12"


def test_parse_license_fields_missing_name_returns_none():
    fields = parse_license_fields("نص عشوائي لا يحتوي بيانات ترخيص")
    assert fields["full_name"] is None


def test_name_match_exact():
    score = name_match_score("نسرين الباش", "نسرين الباش")
    assert score >= 0.95


def test_name_match_different_word_order():
    # Same tokens, different order: should still clear the default match
    # threshold (0.75) even though it won't score as high as an exact match.
    score = name_match_score("الباش نسرين", "نسرين الباش")
    assert score >= 0.8


def test_name_match_unrelated_names_score_low():
    score = name_match_score("نسرين الباش", "محمد خالد")
    assert score < 0.3


def test_name_match_empty_input_is_zero():
    assert name_match_score("", "نسرين الباش") == 0.0
    assert name_match_score("نسرين الباش", None) == 0.0


def test_name_match_tolerates_single_letter_ocr_error_per_word():
    # Registered name vs. an OCR read that dropped one letter from the first
    # word and misread one letter in the second word (real case from
    # /verify-license: "نسرين الاش" vs OCR "سرين الباش"). This should still
    # clear the default match threshold (0.75), since it's the same person.
    score = name_match_score("نسرين الاش", "سرين الباش")
    assert score >= 0.75


def test_name_match_still_rejects_genuinely_different_names():
    # Guard against the fuzzy-matching fix being too lenient: a name that
    # differs by more than a stray letter or two must still fail to match.
    score = name_match_score("نسرين الاش", "محمد الخطيب")
    assert score < 0.75


def test_name_match_rejects_same_first_name_different_family_name():
    # Two different people can share a first name by coincidence while
    # having a completely different family name. An exact match on one
    # token must not be enough to mask a genuinely different other token
    # (real false-accept found while testing: "سرين الحاج" vs OCR
    # "سرين الباش" previously scored 0.8 / is_match=True).
    score = name_match_score("سرين الحاج", "سرين الباش")
    assert score < 0.75
