from __future__ import annotations

import re
from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Inches, Pt, RGBColor


ROOT = Path(r"C:\Users\Re\source\repos\PharmacyGRA_1")
SOURCE = ROOT / "tmp" / "thesis" / "corrected_thesis_ar.md"
COVER = ROOT / "tmp" / "thesis" / "cover-corrected-300.png"
OUTPUT = ROOT / "output" / "documents" / "أطروحة_مشروع_حياة_دوائية_مصححة.docx"

LETTER_WIDTH = Inches(8.5)
LETTER_HEIGHT = Inches(11)
BODY_BLUE = "4472C4"
TEXT_COLOR = "000000"
ARABIC_FONT = "Times New Roman"
LATIN_FONT = "Times New Roman"

LATIN_RE = re.compile(
    r"(https?://\S+|(?:[A-Za-z][A-Za-z0-9]*(?:[.#+/_-][A-Za-z0-9]+)*)(?:\s+(?:[A-Za-z][A-Za-z0-9]*(?:[.#+/_-][A-Za-z0-9]+)*)){0,5})"
)


def set_cell_margins_zero(section):
    section.top_margin = Cm(0)
    section.bottom_margin = Cm(0)
    section.left_margin = Cm(0)
    section.right_margin = Cm(0)
    section.header_distance = Cm(0)
    section.footer_distance = Cm(0)


def set_section_letter(section):
    section.page_width = LETTER_WIDTH
    section.page_height = LETTER_HEIGHT


def set_rtl(paragraph, alignment=WD_ALIGN_PARAGRAPH.JUSTIFY):
    paragraph.alignment = alignment
    p_pr = paragraph._p.get_or_add_pPr()
    bidi = p_pr.find(qn("w:bidi"))
    if bidi is None:
        bidi = OxmlElement("w:bidi")
        p_pr.append(bidi)
    bidi.set(qn("w:val"), "1")


def set_ltr(paragraph, alignment=WD_ALIGN_PARAGRAPH.LEFT):
    paragraph.alignment = alignment
    p_pr = paragraph._p.get_or_add_pPr()
    bidi = p_pr.find(qn("w:bidi"))
    if bidi is None:
        bidi = OxmlElement("w:bidi")
        p_pr.append(bidi)
    bidi.set(qn("w:val"), "0")


def set_run_language(run, latin=False, bold=False, size=14, color=TEXT_COLOR):
    run.font.name = LATIN_FONT if latin else ARABIC_FONT
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.color.rgb = RGBColor.from_string(color)

    r_pr = run._r.get_or_add_rPr()
    r_fonts = r_pr.find(qn("w:rFonts"))
    if r_fonts is None:
        r_fonts = OxmlElement("w:rFonts")
        r_pr.insert(0, r_fonts)
    font_name = LATIN_FONT if latin else ARABIC_FONT
    for attr in ("ascii", "hAnsi", "eastAsia", "cs"):
        r_fonts.set(qn(f"w:{attr}"), font_name)

    rtl = r_pr.find(qn("w:rtl"))
    if rtl is None:
        rtl = OxmlElement("w:rtl")
        r_pr.append(rtl)
    rtl.set(qn("w:val"), "0" if latin else "1")

    lang = r_pr.find(qn("w:lang"))
    if lang is None:
        lang = OxmlElement("w:lang")
        r_pr.append(lang)
    lang.set(qn("w:val"), "en-US" if latin else "ar-SA")
    lang.set(qn("w:bidi"), "ar-SA")


def add_mixed_text(paragraph, text, *, bold=False, size=14, color=TEXT_COLOR):
    cursor = 0
    for match in LATIN_RE.finditer(text):
        if match.start() > cursor:
            run = paragraph.add_run(text[cursor : match.start()])
            set_run_language(run, latin=False, bold=bold, size=size, color=color)
        run = paragraph.add_run("\u200e" + match.group(0) + "\u200e")
        set_run_language(run, latin=True, bold=bold, size=size, color=color)
        cursor = match.end()
    if cursor < len(text):
        run = paragraph.add_run(text[cursor:])
        set_run_language(run, latin=False, bold=bold, size=size, color=color)


def add_field(paragraph, instruction):
    run = paragraph.add_run()
    begin = OxmlElement("w:fldChar")
    begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = instruction
    separate = OxmlElement("w:fldChar")
    separate.set(qn("w:fldCharType"), "separate")
    placeholder = OxmlElement("w:t")
    placeholder.text = "يُحدَّث الحقل تلقائيًا عند فتح الملف"
    end = OxmlElement("w:fldChar")
    end.set(qn("w:fldCharType"), "end")
    for element in (begin, instr, separate, placeholder, end):
        run._r.append(element)
    return run


def set_page_number_start(section, start):
    sect_pr = section._sectPr
    pg_num_type = sect_pr.find(qn("w:pgNumType"))
    if pg_num_type is None:
        pg_num_type = OxmlElement("w:pgNumType")
        sect_pr.append(pg_num_type)
    pg_num_type.set(qn("w:start"), str(start))


def configure_styles(doc):
    normal = doc.styles["Normal"]
    normal.font.name = ARABIC_FONT
    normal.font.size = Pt(14)
    normal.font.color.rgb = RGBColor.from_string(TEXT_COLOR)
    normal.paragraph_format.line_spacing_rule = WD_LINE_SPACING.ONE_POINT_FIVE
    normal.paragraph_format.space_after = Pt(6)

    for style_name, size, color, centered in (
        ("Heading 1", 19, "000000", False),
        ("Heading 2", 16, BODY_BLUE, False),
        ("Heading 3", 14, BODY_BLUE, False),
    ):
        style = doc.styles[style_name]
        style.font.name = ARABIC_FONT
        style.font.size = Pt(size)
        style.font.bold = True
        style.font.color.rgb = RGBColor.from_string(color)
        style.paragraph_format.keep_with_next = True
        style.paragraph_format.space_before = Pt(12)
        style.paragraph_format.space_after = Pt(8)

    if "Arabic TOC Title" not in [style.name for style in doc.styles]:
        toc_title = doc.styles.add_style("Arabic TOC Title", WD_STYLE_TYPE.PARAGRAPH)
    else:
        toc_title = doc.styles["Arabic TOC Title"]
    toc_title.font.name = ARABIC_FONT
    toc_title.font.size = Pt(20)
    toc_title.font.bold = True
    toc_title.paragraph_format.space_after = Pt(16)

    for toc_name in ("TOC 1", "TOC 2", "TOC 3"):
        if toc_name in [style.name for style in doc.styles]:
            style = doc.styles[toc_name]
            style.font.name = ARABIC_FONT
            style.font.size = Pt(12)


def configure_document_defaults(doc):
    styles = doc.styles
    normal = styles["Normal"]
    r_pr = normal.element.get_or_add_rPr()
    lang = r_pr.find(qn("w:lang"))
    if lang is None:
        lang = OxmlElement("w:lang")
        r_pr.append(lang)
    lang.set(qn("w:val"), "ar-SA")
    lang.set(qn("w:bidi"), "ar-SA")

    settings = doc.settings.element
    update_fields = settings.find(qn("w:updateFields"))
    if update_fields is None:
        update_fields = OxmlElement("w:updateFields")
        settings.append(update_fields)
    update_fields.set(qn("w:val"), "true")


def add_cover(doc):
    section = doc.sections[0]
    set_section_letter(section)
    set_cell_margins_zero(section)
    section.different_first_page_header_footer = True

    paragraph = doc.add_paragraph()
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    paragraph.paragraph_format.space_before = Pt(0)
    paragraph.paragraph_format.space_after = Pt(0)
    paragraph.paragraph_format.line_spacing = Pt(1)
    run = paragraph.add_run()
    run.add_picture(str(COVER), width=Inches(8.49), height=Inches(10.98))


def add_body_section(doc):
    section = doc.add_section(WD_SECTION.NEW_PAGE)
    set_section_letter(section)
    section.top_margin = Cm(1.85)
    section.bottom_margin = Cm(1.8)
    section.left_margin = Cm(2.15)
    section.right_margin = Cm(2.15)
    section.header_distance = Cm(0.8)
    section.footer_distance = Cm(0.9)
    section.different_first_page_header_footer = False
    section.footer.is_linked_to_previous = False
    set_page_number_start(section, 2)

    footer = section.footer.paragraphs[0]
    footer.clear()
    footer.alignment = WD_ALIGN_PARAGRAPH.CENTER
    set_rtl(footer, WD_ALIGN_PARAGRAPH.CENTER)
    page_run = add_field(footer, "PAGE")
    set_run_language(page_run, latin=True, size=11)
    return section


def add_toc(doc):
    title = doc.add_paragraph(style="Arabic TOC Title")
    set_rtl(title, WD_ALIGN_PARAGRAPH.CENTER)
    add_mixed_text(title, "فهرس المحتويات", bold=True, size=20)

    toc = doc.add_paragraph()
    set_rtl(toc, WD_ALIGN_PARAGRAPH.RIGHT)
    add_field(toc, r'TOC \\o "1-2" \\h \\z \\u')
    add_abbreviations(doc)


def add_abbreviations(doc):
    title = doc.add_paragraph()
    set_rtl(title, WD_ALIGN_PARAGRAPH.RIGHT)
    title.paragraph_format.keep_with_next = True
    title.paragraph_format.space_before = Pt(12)
    title.paragraph_format.space_after = Pt(6)
    add_mixed_text(
        title,
        "قائمة الاختصارات والمصطلحات",
        bold=True,
        size=16,
        color=BODY_BLUE,
    )

    items = (
        "واجهة برمجة التطبيقات (API): عقد منظم للاتصال بين الأنظمة.",
        "رمز الويب بصيغة JSON (JWT): رمز يُستخدم لإثبات الجلسة والصلاحيات.",
        "كائن نقل البيانات (DTO): نموذج مخصص لطلبات الواجهة واستجاباتها.",
        "الربط الكائني العلائقي (ORM): تحويل الكيانات البرمجية إلى بيانات علائقية.",
        "لغة الاستعلامات المهيكلة (SQL): لغة التعامل مع قاعدة البيانات.",
        "بروتوكولا HTTP وHTTPS: نقل طلبات الويب، مع تشفير الاتصال في HTTPS.",
        "نظام تحديد الموقع (GPS): الحصول على إحداثيات الجهاز بعد موافقة المستخدم.",
        "بيانات الخرائط المفتوحة (OSM): المصدر المستخدم لطبقات الخريطة.",
        "محرك المسارات المفتوح (OSRM): خدمة حساب المسار بين نقطتين.",
        "التعرف الضوئي على الحروف (OCR): استخراج النص من الصورة أو المستند.",
        "الاسترجاع المعزز بالتوليد (RAG): ربط الإجابة بسياق مسترجع من دليل معرفي.",
        "خوارزمية ترتيب النصوص (BM25): قياس صلة المستند بعبارة البحث.",
        "رمز الاستجابة السريعة (QR): تمثيل مرئي لبيانات قابلة للمسح.",
        "حزمة تطوير البرمجيات (SDK): أدوات ومكتبات بناء المشروع وتشغيله.",
    )
    for item in items:
        paragraph = doc.add_paragraph()
        set_rtl(paragraph, WD_ALIGN_PARAGRAPH.RIGHT)
        paragraph.paragraph_format.space_after = Pt(1)
        paragraph.paragraph_format.line_spacing = 1.0
        add_mixed_text(paragraph, "• " + item, size=10.5)


def add_body_paragraph(doc, text):
    paragraph = doc.add_paragraph()
    set_rtl(paragraph, WD_ALIGN_PARAGRAPH.JUSTIFY)
    paragraph.paragraph_format.line_spacing_rule = WD_LINE_SPACING.ONE_POINT_FIVE
    paragraph.paragraph_format.space_after = Pt(6)
    paragraph.paragraph_format.widow_control = True
    add_mixed_text(paragraph, text, size=14)
    return paragraph


def add_bullet(doc, text):
    paragraph = doc.add_paragraph(style="List Bullet")
    set_rtl(paragraph, WD_ALIGN_PARAGRAPH.RIGHT)
    paragraph.paragraph_format.right_indent = Cm(0.35)
    paragraph.paragraph_format.left_indent = Cm(0)
    paragraph.paragraph_format.line_spacing = 1.25
    paragraph.paragraph_format.space_after = Pt(3)
    add_mixed_text(paragraph, text, size=14)
    return paragraph


def add_numbered_reference(doc, text):
    paragraph = doc.add_paragraph()
    has_arabic = bool(re.search(r"[\u0600-\u06ff]", text))
    if has_arabic:
        set_rtl(paragraph, WD_ALIGN_PARAGRAPH.JUSTIFY)
        paragraph.paragraph_format.first_line_indent = Cm(-0.45)
        paragraph.paragraph_format.right_indent = Cm(0.45)
    else:
        set_ltr(paragraph, WD_ALIGN_PARAGRAPH.LEFT)
        paragraph.paragraph_format.first_line_indent = Cm(-0.45)
        paragraph.paragraph_format.left_indent = Cm(0.45)
    paragraph.paragraph_format.line_spacing = 1.15
    paragraph.paragraph_format.space_after = Pt(5)
    url_match = re.search(r"\s+(https?://\S+)\s*$", text)
    if url_match:
        description = text[: url_match.start()].rstrip()
        if has_arabic:
            add_mixed_text(paragraph, description, size=12)
        else:
            description_run = paragraph.add_run("\u200e" + description + "\u200e")
            set_run_language(description_run, latin=True, size=12)
        paragraph.add_run().add_break()
        url_run = paragraph.add_run("\u200e" + url_match.group(1) + "\u200e")
        set_run_language(url_run, latin=True, size=10, color="404040")
    else:
        if has_arabic:
            add_mixed_text(paragraph, text, size=12)
        else:
            description_run = paragraph.add_run("\u200e" + text + "\u200e")
            set_run_language(description_run, latin=True, size=12)
    return paragraph


def add_heading(doc, level, text):
    paragraph = doc.add_paragraph(style=f"Heading {level}")
    set_rtl(paragraph, WD_ALIGN_PARAGRAPH.RIGHT)
    if level == 1:
        if len(doc.paragraphs) > 4:
            paragraph.paragraph_format.page_break_before = True
        size, color = 19, "000000"
    elif level == 2:
        size, color = 16, BODY_BLUE
    else:
        size, color = 14, BODY_BLUE
    add_mixed_text(paragraph, text, bold=True, size=size, color=color)
    return paragraph


def add_markdown(doc):
    lines = SOURCE.read_text(encoding="utf-8").splitlines()
    for raw_line in lines:
        line = raw_line.strip()
        if not line:
            continue
        if line.startswith("### "):
            add_heading(doc, 3, line[4:])
        elif line.startswith("## "):
            add_heading(doc, 2, line[3:])
        elif line.startswith("# "):
            add_heading(doc, 1, line[2:])
        elif line.startswith("- "):
            add_bullet(doc, line[2:])
        elif re.match(r"^\d+\.\s", line):
            add_numbered_reference(doc, line)
        else:
            add_body_paragraph(doc, line)


def remove_empty_trailing_paragraph(doc):
    paragraph = doc.paragraphs[-1]
    if not paragraph.text and len(paragraph._p) == 1:
        paragraph._element.getparent().remove(paragraph._element)


def main():
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    doc = Document()
    configure_styles(doc)
    configure_document_defaults(doc)
    add_cover(doc)
    add_body_section(doc)
    add_toc(doc)
    add_markdown(doc)
    remove_empty_trailing_paragraph(doc)

    core = doc.core_properties
    core.title = "تطبيق ذكي للبحث عن الصيدليات وإدارة طلبات الدواء"
    core.subject = "أطروحة مشروع تخرج مصححة وفق النسخة المنفذة"
    core.author = "عائشة الخطيب، لينا حياني، إيمان حبار، عمران الانطكلي، أحمد جيعان"
    core.comments = "تمت مراجعة المحتوى وفق مستودعات Backend وReact وFlutter مع الحفاظ على الهوية البصرية للأصل."

    doc.save(OUTPUT)
    print(OUTPUT)


if __name__ == "__main__":
    main()
