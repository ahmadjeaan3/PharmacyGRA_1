from scripts.build_clinical_knowledge import (
    deduplicate,
    extract_ingredient_names,
    normalized_name,
)


def test_extract_ingredient_names_removes_strength_and_form_noise():
    assert extract_ingredient_names("(10 tablets) Acarbose 50mg / tab") == ["acarbose"]


def test_extract_ingredient_names_splits_combinations():
    assert extract_ingredient_names("Amoxicillin 500 mg + Clavulanic Acid 125 mg") == [
        "amoxicillin",
        "clavulanic acid",
    ]


def test_normalized_name_is_case_and_punctuation_insensitive():
    assert normalized_name("Acetyl-L-Carnitine") == normalized_name("acetyl l carnitine")


def test_deduplicate_keeps_different_sections():
    common = {"source": "openFDA", "title": "Drug", "content": "Text"}
    records = [
        {**common, "section": "Warnings"},
        {**common, "section": "Warnings"},
        {**common, "section": "Dosage"},
    ]

    assert len(deduplicate(records)) == 2
