# Medical knowledge source policy

The chatbot retrieval index is ingredient-driven and keeps every clinical passage tied to its original source URL. Generated data and raw downloads stay outside Git; only the importer and this policy are versioned.

## Enabled now

| Source | Usage | Local status | Refresh |
|---|---|---|---|
| openFDA Drug Labels | Indications, dosage, contraindications, warnings, adverse effects, interactions, pregnancy, overdose, storage | Imported only for exact catalogue ingredient matches | Monthly |
| RxNorm API | Exact normalized ingredient name and RxCUI mapping | Imported only when the candidate name exactly matches | Monthly |
| MedlinePlus XML | Patient-friendly disease, symptom, test, and prevention topics | Full official XML snapshot | Weekly or with the published snapshot |
| Syrian catalogue | Product names, manufacturers, strengths, forms, and packages | Existing local catalogue; primary product source | With every official/local catalogue update |

The current local build is generated with:

```powershell
python scripts\build_clinical_knowledge.py --workers 4 --medlineplus-xml Data\source_downloads\medlineplus\mplus_topics_2026-08-11.xml
```

Pass an openFDA API key with `--openfda-api-key` for larger scheduled refreshes. The importer caches raw responses and writes an atomic checkpoint every 25 ingredients.

## Deliberately not bundled

| Source | Reason / requirement before enabling |
|---|---|
| DDInter 2.0 | Rights are reserved. Obtain written redistribution/API permission and document the allowed deployment scope first. |
| DrugBank | Requires the appropriate academic or commercial licence. Do not copy website data. |
| WHO ICD-11 API | Requires WHO OAuth client credentials. Add secrets through deployment configuration, never Git. |
| WHO ATC/DDD | Licence/attribution must be confirmed. DDD must never be shown as a patient dose. |
| DailyMed full download | Too large for this ingredient-focused service. Fetch only matching SPL documents when needed. |
| EMA medicine data | Add as a separately versioned official snapshot after defining EU/US conflict precedence. |
| HPO | Terminology expansion only; it must not be used as a diagnosis engine. |
| USDA FoodData Central | Optional nutrition domain; requires a separate intent and citation path so it cannot be confused with drug advice. |

## Safety rules

- Retrieved text is evidence, not a diagnosis or prescription.
- Never infer a patient-specific dose from catalogue strength, ATC, or DDD.
- Emergency, overdose, pregnancy, paediatric, and severe-allergy requests remain under the service safety router.
- Conflicting sources are presented with their names and links; the model must not silently merge them.
- Syrian products require Syrian leaflets/registration data when available. FDA or EMA information describes the ingredient or foreign label and does not prove local approval.
- High-risk interactions must be verified against an official label and reviewed by a pharmacist before public clinical use.
