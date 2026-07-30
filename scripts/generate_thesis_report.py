from pathlib import Path
import re

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "docs" / "تقرير_مشروع_حياة_دوائية.md"
OUTPUT = ROOT / "docs" / "تقرير_مشروع_حياة_دوائية.docx"


def set_rtl(paragraph):
    paragraph.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    p_pr = paragraph._p.get_or_add_pPr()
    bidi = p_pr.find(qn("w:bidi"))
    if bidi is None:
        bidi = OxmlElement("w:bidi")
        p_pr.append(bidi)


def shade(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def add_text_with_bold(paragraph, text):
    parts = re.split(r"(\*\*.*?\*\*)", text)
    for part in parts:
        if part.startswith("**") and part.endswith("**"):
            run = paragraph.add_run(part[2:-2])
            run.bold = True
        else:
            paragraph.add_run(part)


doc = Document()
section = doc.sections[0]
section.top_margin = Cm(2)
section.bottom_margin = Cm(2)
section.left_margin = Cm(2.2)
section.right_margin = Cm(2.2)

styles = doc.styles
styles["Normal"].font.name = "Arial"
styles["Normal"].font.size = Pt(12)
for style_name, size, color in [
    ("Title", 26, "123F49"),
    ("Heading 1", 20, "123F49"),
    ("Heading 2", 16, "216474"),
    ("Heading 3", 14, "287184"),
]:
    style = styles[style_name]
    style.font.name = "Arial"
    style.font.size = Pt(size)
    style.font.color.rgb = RGBColor.from_string(color)
    style.font.bold = True

lines = SOURCE.read_text(encoding="utf-8").splitlines()
i = 0
while i < len(lines):
    line = lines[i].strip()
    if not line or line == "---":
        i += 1
        continue
    if line.startswith("|") and i + 1 < len(lines) and set(lines[i + 1].replace("|", "").replace("-", "").replace(":", "").strip()) == set():
        headers = [x.strip() for x in line.strip("|").split("|")]
        i += 2
        rows = []
        while i < len(lines) and lines[i].strip().startswith("|"):
            rows.append([x.strip() for x in lines[i].strip().strip("|").split("|")])
            i += 1
        table = doc.add_table(rows=1, cols=len(headers))
        table.alignment = WD_TABLE_ALIGNMENT.CENTER
        table.style = "Table Grid"
        for index, value in enumerate(headers):
            cell = table.rows[0].cells[index]
            cell.text = value
            shade(cell, "DCEFED")
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            for paragraph in cell.paragraphs:
                set_rtl(paragraph)
                for run in paragraph.runs:
                    run.bold = True
        for row in rows:
            cells = table.add_row().cells
            for index, value in enumerate(row):
                cells[index].text = value
                for paragraph in cells[index].paragraphs:
                    set_rtl(paragraph)
        continue
    if line.startswith("# "):
        paragraph = doc.add_paragraph(style="Title")
        add_text_with_bold(paragraph, line[2:])
        paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    elif line.startswith("## "):
        paragraph = doc.add_paragraph(style="Heading 1")
        add_text_with_bold(paragraph, line[3:])
        set_rtl(paragraph)
    elif line.startswith("### "):
        paragraph = doc.add_paragraph(style="Heading 2")
        add_text_with_bold(paragraph, line[4:])
        set_rtl(paragraph)
    elif re.match(r"^\d+\.\s", line):
        paragraph = doc.add_paragraph(style="List Number")
        add_text_with_bold(paragraph, re.sub(r"^\d+\.\s*", "", line))
        set_rtl(paragraph)
    elif line.startswith("- "):
        paragraph = doc.add_paragraph(style="List Bullet")
        add_text_with_bold(paragraph, line[2:])
        set_rtl(paragraph)
    else:
        paragraph = doc.add_paragraph()
        add_text_with_bold(paragraph, line.replace("  ", " "))
        set_rtl(paragraph)
        paragraph.paragraph_format.space_after = Pt(6)
        paragraph.paragraph_format.line_spacing = 1.25
    i += 1

for section in doc.sections:
    footer = section.footer.paragraphs[0]
    footer.text = "مشروع حياة دوائية — تقرير مشروع التخرج"
    footer.alignment = WD_ALIGN_PARAGRAPH.CENTER
    footer.runs[0].font.size = Pt(9)
    footer.runs[0].font.color.rgb = RGBColor(110, 130, 135)

doc.save(OUTPUT)
print(OUTPUT)
