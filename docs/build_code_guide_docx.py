"""Generate the Krona code-guide DOCX (and its cover image).

Run with the bundled Python:
    python docs/build_code_guide_docx.py
"""
from __future__ import annotations

import math
import random
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageFilter
from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_LINE_SPACING, WD_TAB_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor, Inches
from docx.enum.text import WD_COLOR_INDEX
from docx.opc.constants import RELATIONSHIP_TYPE as RT

ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "docs"
GUIDE_MD = DOCS / "CODE_GUIDE.md"
COVER_PNG = DOCS / "cover.png"
OUT_DOCX = DOCS / "CODE_GUIDE.docx"

FOREST = RGBColor(0x08, 0x2B, 0x1F)
EMERALD = RGBColor(0x17, 0x6A, 0x4F)
SAGE = RGBColor(0x5C, 0x86, 0x70)
INK = RGBColor(0x10, 0x25, 0x1B)
MUTED = RGBColor(0x6F, 0x81, 0x75)
CREAM = RGBColor(0xF3, 0xF0, 0xE5)

FONT_GEORGIA = r"C:\Windows\Fonts\georgia.ttf"
FONT_GEORGIA_B = r"C:\Windows\Fonts\georgiab.ttf"
FONT_GEORGIA_I = r"C:\Windows\Fonts\georgiai.ttf"
FONT_SANS = r"C:\Windows\Fonts\segoeui.ttf"
FONT_SANS_B = r"C:\Windows\Fonts\segoeuib.ttf"
FONT_SANS_I = r"C:\Windows\Fonts\segoeuii.ttf"
FONT_CODE = r"C:\Windows\Fonts\consola.ttf"


# ---------------------------------------------------------------------------
# Cover
# ---------------------------------------------------------------------------
def draw_spaced_text(draw, xy, text, font, fill, spacing=4):
    x, y = xy
    for char in text:
        draw.text((x, y), char, font=font, fill=fill)
        x += font.getlength(char) + spacing
    return x


def draw_branch(draw, x, y, angle, length, depth, color, rng):
    if depth <= 0 or length < 8:
        return
    x2 = x + math.cos(angle) * length
    y2 = y + math.sin(angle) * length
    width = max(1, int(depth * 0.75))
    draw.line((x, y, x2, y2), fill=color, width=width)
    if depth <= 2:
        r = rng.uniform(1.0, 2.8)
        draw.ellipse((x2 - r, y2 - r, x2 + r, y2 + r), fill=(159, 196, 168, 55))
    for delta, factor in ((-0.38, 0.68), (0.32, 0.72), (-0.08, 0.62)):
        draw_branch(draw, x2, y2, angle + delta + rng.uniform(-0.08, 0.08),
                    length * factor, depth - 1, color, rng)


def make_cover() -> None:
    W, H = 1240, 1754
    img = Image.new("RGB", (W, H), (7, 40, 29))
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)

    # Very subtle rings behind the title.
    for radius, alpha in ((690, 20), (540, 16), (390, 14), (250, 12)):
        d.ellipse((1080 - radius, 1050 - radius, 1080 + radius, 1050 + radius),
                  outline=(159, 196, 168, alpha), width=1)

    # Botanical line drawing on the right.
    rng = random.Random(7)
    draw_branch(d, 1075, 1570, -math.pi / 2, 300, 6, (159, 196, 168, 78), rng)

    # Faint paper grain.
    noise = Image.effect_noise((W, H), 19).convert("L")
    noise = noise.filter(ImageFilter.GaussianBlur(0.3))
    grain = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    grain.putalpha(noise.point(lambda v: int(v * 0.055)))

    img = Image.alpha_composite(img.convert("RGBA"), overlay)
    img = Image.alpha_composite(img, grain)
    draw = ImageDraw.Draw(img)

    cream = (243, 240, 229)
    sage = (159, 196, 168)
    muted = (169, 189, 174)

    small = ImageFont.truetype(FONT_SANS, 17)
    label = ImageFont.truetype(FONT_SANS_B, 18)
    brand = ImageFont.truetype(FONT_GEORGIA_B, 64)
    title_i = ImageFont.truetype(FONT_GEORGIA_I, 92)
    title_b = ImageFont.truetype(FONT_GEORGIA_B, 150)
    title_i_big = ImageFont.truetype(FONT_GEORGIA_I, 158)
    body = ImageFont.truetype(FONT_SANS, 24)
    tiny = ImageFont.truetype(FONT_SANS, 15)

    # Top brand block
    draw_spaced_text(draw, (104, 94), "КРОНА", brand, cream, 5)
    draw.text((108, 180), "ПИТОМНИК ВЗРОСЛЫХ ДЕРЕВЬЕВ", font=small, fill=muted)
    draw.line((104, 240, 1136, 240), fill=(159, 196, 168, 80), width=1)

    draw.text((108, 306), "УЧЕБНЫЙ ПРОЕКТ  ·  ASP.NET CORE 8  ·  C#", font=label, fill=sage)

    draw.text((104, 390), "Подробный", font=title_i, fill=cream)
    draw.text((104, 500), "разбор", font=title_b, fill=cream)
    draw.text((104, 660), "кода", font=title_i_big, fill=sage)

    draw.line((108, 882, 560, 882), fill=(159, 196, 168, 100), width=1)

    draw.multiline_text(
        (108, 926),
        "Архитектура, модели, сервисы, контроллеры,\nRazor, CSS, JavaScript и JSON API",
        font=body,
        fill=(214, 226, 211),
        spacing=12,
    )

    # Bottom metadata
    draw.line((104, 1565, 1136, 1565), fill=(159, 196, 168, 70), width=1)
    draw.text((108, 1594), "github.com/4sqc4/Aspnetsda", font=small, fill=(204, 220, 204))
    draw.text((108, 1632), "Декабрь 2026  ·  версия 1.0", font=tiny, fill=(137, 160, 144))
    draw.text((980, 1594), "KRONA", font=ImageFont.truetype(FONT_SANS_B, 18), fill=sage)

    img.convert("RGB").save(COVER_PNG, "PNG", optimize=True)
    print("cover:", COVER_PNG, img.size)


# ---------------------------------------------------------------------------
# DOCX helpers
# ---------------------------------------------------------------------------
def set_cell_shading(cell, hex_color: str):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), hex_color)
    tc_pr.append(shd)


def set_paragraph_shading(paragraph, hex_color: str):
    p_pr = paragraph._p.get_or_add_pPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), hex_color)
    p_pr.append(shd)


def set_paragraph_border(paragraph, color="D8D2C2", size="6", side="left"):
    p_pr = paragraph._p.get_or_add_pPr()
    p_bdr = p_pr.find(qn("w:pBdr"))
    if p_bdr is None:
        p_bdr = OxmlElement("w:pBdr")
        p_pr.append(p_bdr)
    border = OxmlElement(f"w:{side}")
    border.set(qn("w:val"), "single")
    border.set(qn("w:sz"), size)
    border.set(qn("w:space"), "8")
    border.set(qn("w:color"), color)
    p_bdr.append(border)


def add_page_number(paragraph):
    run = paragraph.add_run()
    fld_char1 = OxmlElement("w:fldChar")
    fld_char1.set(qn("w:fldCharType"), "begin")
    instr_text = OxmlElement("w:instrText")
    instr_text.set(qn("xml:space"), "preserve")
    instr_text.text = " PAGE "
    fld_char2 = OxmlElement("w:fldChar")
    fld_char2.set(qn("w:fldCharType"), "end")
    run._r.append(fld_char1)
    run._r.append(instr_text)
    run._r.append(fld_char2)


def add_hyperlink(paragraph, url: str, text: str):
    part = paragraph.part
    r_id = part.relate_to(url, RT.HYPERLINK, is_external=True)
    hyperlink = OxmlElement("w:hyperlink")
    hyperlink.set(qn("r:id"), r_id)
    new_run = OxmlElement("w:r")
    r_pr = OxmlElement("w:rPr")
    color = OxmlElement("w:color")
    color.set(qn("w:val"), "176A4F")
    r_pr.append(color)
    underline = OxmlElement("w:u")
    underline.set(qn("w:val"), "single")
    r_pr.append(underline)
    new_run.append(r_pr)
    t = OxmlElement("w:t")
    t.text = text
    t.set(qn("xml:space"), "preserve")
    new_run.append(t)
    hyperlink.append(new_run)
    paragraph._p.append(hyperlink)


INLINE_RE = re.compile(r"(\*\*.+?\*\*|`.+?`|\[[^\]]+\]\([^)]+\)|<https?://[^>]+>)")


def add_inline(paragraph, text: str, bold: bool = False, size=None, color=None):
    position = 0
    for match in INLINE_RE.finditer(text):
        if match.start() > position:
            run = paragraph.add_run(text[position:match.start()])
            run.bold = bold
            if size:
                run.font.size = Pt(size)
            if color:
                run.font.color.rgb = color
        token = match.group(0)
        if token.startswith("**") and token.endswith("**"):
            run = paragraph.add_run(token[2:-2])
            run.bold = True
            if size:
                run.font.size = Pt(size)
            if color:
                run.font.color.rgb = color
        elif token.startswith("`") and token.endswith("`"):
            run = paragraph.add_run(token[1:-1])
            run.font.name = "Consolas"
            run._element.rPr.rFonts.set(qn("w:eastAsia"), "Consolas")
            run.font.size = Pt((size or 10.5) - 1.5)
            run.font.color.rgb = RGBColor(0x0B, 0x3A, 0x2A)
        elif token.startswith("[") and "](" in token:
            label, url = re.match(r"\[([^\]]+)\]\(([^)]+)\)", token).groups()
            add_hyperlink(paragraph, url, label)
        elif token.startswith("<http"):
            url = token[1:-1]
            add_hyperlink(paragraph, url, url)
        position = match.end()
    if position < len(text):
        run = paragraph.add_run(text[position:])
        run.bold = bold
        if size:
            run.font.size = Pt(size)
        if color:
            run.font.color.rgb = color


def add_heading(doc, text: str, level: int):
    clean = re.sub(r"[`*]", "", text).strip()
    paragraph = doc.add_paragraph(style=f"Heading {level}")
    paragraph.paragraph_format.keep_with_next = True
    run = paragraph.add_run(clean)
    if level == 2:
        run.font.size = Pt(19)
        run.font.color.rgb = FOREST
        run.font.name = "Georgia"
        paragraph.paragraph_format.space_before = Pt(26)
        paragraph.paragraph_format.space_after = Pt(10)
        set_paragraph_border(paragraph, color="D8D2C2", size="6", side="bottom")
    elif level == 3:
        run.font.size = Pt(13)
        run.font.color.rgb = EMERALD
        run.font.name = "Georgia"
        paragraph.paragraph_format.space_before = Pt(14)
        paragraph.paragraph_format.space_after = Pt(5)
    elif level == 1:
        run.font.size = Pt(26)
        run.font.color.rgb = FOREST
        run.font.name = "Georgia"
    elif level == 4:
        run.font.size = Pt(11)
        run.font.color.rgb = FOREST
        run.font.name = "Segoe UI"
        run.bold = True
        paragraph.paragraph_format.space_before = Pt(10)
        paragraph.paragraph_format.space_after = Pt(3)


def add_paragraph(doc, text: str):
    paragraph = doc.add_paragraph(style="Body Text KB")
    add_inline(paragraph, text)
    return paragraph


def add_bullets(doc, items: list[str], numbered: bool = False):
    if numbered:
        # Ручная нумерация: стандартный List Number в Word продолжает счёт
        # через все списки документа, а нам нужен сброс на 1 в каждом списке.
        for index, item in enumerate(items, start=1):
            paragraph = doc.add_paragraph(style="Numbered KB")
            paragraph.add_run(f"{index}.  ").bold = True
            add_inline(paragraph, item)
        return

    for item in items:
        paragraph = doc.add_paragraph(style="List Bullet KB")
        add_inline(paragraph, item)


def add_table(doc, rows: list[list[str]]):
    if not rows:
        return
    cols = max(len(row) for row in rows)
    table = doc.add_table(rows=len(rows), cols=cols)
    table.style = "Table Grid"
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = True
    for r_index, row in enumerate(rows):
        for c_index in range(cols):
            cell = table.cell(r_index, c_index)
            cell.text = ""
            p = cell.paragraphs[0]
            p.paragraph_format.space_before = Pt(1)
            p.paragraph_format.space_after = Pt(1)
            p.paragraph_format.line_spacing = 1.05
            value = row[c_index] if c_index < len(row) else ""
            add_inline(p, value, bold=(r_index == 0), size=8.4)
            if r_index == 0:
                set_cell_shading(cell, "082B1F")
                for run in p.runs:
                    run.font.color.rgb = RGBColor(0xF3, 0xF0, 0xE5)
                    run.bold = True
            elif r_index % 2 == 0:
                set_cell_shading(cell, "F7F5EC")
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def add_code_block(doc, code: str):
    paragraph = doc.add_paragraph(style="Code KB")
    paragraph.paragraph_format.keep_together = True
    set_paragraph_shading(paragraph, "F2F0E6")
    set_paragraph_border(paragraph, color="D6D0BE", size="4", side="left")
    lines = code.splitlines() or [""]
    for index, line in enumerate(lines):
        run = paragraph.add_run(line)
        run.font.name = "Consolas"
        run._element.rPr.rFonts.set(qn("w:eastAsia"), "Consolas")
        run.font.size = Pt(8.2)
        run.font.color.rgb = RGBColor(0x1B, 0x33, 0x27)
        if index < len(lines) - 1:
            run.add_break()
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def add_quote(doc, text: str):
    paragraph = doc.add_paragraph(style="Quote KB")
    add_inline(paragraph, text)
    set_paragraph_border(paragraph, color="176A4F", size="14", side="left")


def setup_document() -> tuple[Document, list[str], list[str]]:
    raw_lines = GUIDE_MD.read_text(encoding="utf-8").splitlines()
    h2_all = [line[3:].strip() for line in raw_lines if line.startswith("## ")]
    toc_items = [re.sub(r"[`*]", "", h) for h in h2_all]

    doc = Document()
    doc.core_properties.title = "КРОНА — подробный разбор кода"
    doc.core_properties.author = "4sqc4"
    doc.core_properties.subject = "ASP.NET Core 8 MVC: архитектура, код, API"
    doc.core_properties.keywords = "ASP.NET Core, C#, MVC, Razor, учебный проект"
    doc.core_properties.comments = "Документ создан для проекта https://github.com/4sqc4/Aspnetsda"

    # Normal style
    normal = doc.styles["Normal"]
    normal.font.name = "Segoe UI"
    normal.font.size = Pt(10.5)
    normal.font.color.rgb = INK
    normal.element.rPr.rFonts.set(qn("w:eastAsia"), "Segoe UI")

    # Custom styles
    body = doc.styles.add_style("Body Text KB", 1)
    body.base_style = doc.styles["Normal"]
    body.font.name = "Segoe UI"
    body.font.size = Pt(10.5)
    body.paragraph_format.line_spacing = 1.35
    body.paragraph_format.space_after = Pt(7)
    body.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY

    code_style = doc.styles.add_style("Code KB", 1)
    code_style.base_style = doc.styles["Normal"]
    code_style.font.name = "Consolas"
    code_style.font.size = Pt(8.2)
    code_style.paragraph_format.space_before = Pt(3)
    code_style.paragraph_format.space_after = Pt(9)
    code_style.paragraph_format.line_spacing = 1.0
    code_style.paragraph_format.left_indent = Cm(0.35)
    code_style.paragraph_format.right_indent = Cm(0.15)

    bullet = doc.styles.add_style("List Bullet KB", 1)
    bullet.base_style = doc.styles["List Bullet"]
    bullet.font.name = "Segoe UI"
    bullet.font.size = Pt(10.2)
    bullet.paragraph_format.space_after = Pt(3)
    bullet.paragraph_format.line_spacing = 1.3

    number = doc.styles.add_style("Numbered KB", 1)
    number.base_style = doc.styles["Normal"]
    number.font.name = "Segoe UI"
    number.font.size = Pt(10.2)
    number.paragraph_format.left_indent = Cm(0.8)
    number.paragraph_format.first_line_indent = Cm(-0.6)
    number.paragraph_format.space_after = Pt(3)
    number.paragraph_format.line_spacing = 1.3

    quote = doc.styles.add_style("Quote KB", 1)
    quote.base_style = doc.styles["Normal"]
    quote.font.name = "Georgia"
    quote.font.size = Pt(11.5)
    quote.font.italic = True
    quote.font.color.rgb = RGBColor(0x30, 0x4B, 0x3B)
    quote.paragraph_format.left_indent = Cm(0.6)
    quote.paragraph_format.space_before = Pt(6)
    quote.paragraph_format.space_after = Pt(10)

    # Cover section
    section = doc.sections[0]
    section.page_width = Cm(21)
    section.page_height = Cm(29.7)
    section.top_margin = Cm(0)
    section.bottom_margin = Cm(0)
    section.left_margin = Cm(0)
    section.right_margin = Cm(0)
    section.header_distance = Cm(0)
    section.footer_distance = Cm(0)

    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(COVER_PNG), width=Cm(21), height=Cm(29.7))

    # Content section
    section = doc.add_section(WD_SECTION.NEW_PAGE)
    section.page_width = Cm(21)
    section.page_height = Cm(29.7)
    section.top_margin = Cm(2.1)
    section.bottom_margin = Cm(1.9)
    section.left_margin = Cm(2.0)
    section.right_margin = Cm(2.0)
    section.header_distance = Cm(0.9)
    section.footer_distance = Cm(0.9)

    header = section.header
    header.is_linked_to_previous = False
    hp = header.paragraphs[0]
    hp.text = ""
    hp.alignment = WD_ALIGN_PARAGRAPH.LEFT
    run = hp.add_run("КРОНА  ·  ПОДРОБНЫЙ РАЗБОР КОДА")
    run.font.name = "Segoe UI"
    run.font.size = Pt(7.5)
    run.font.color.rgb = MUTED
    run.bold = True
    run2 = hp.add_run("   ·   ASP.NET CORE 8")
    run2.font.name = "Segoe UI"
    run2.font.size = Pt(7.5)
    run2.font.color.rgb = EMERALD
    run2.bold = True

    footer = section.footer
    footer.is_linked_to_previous = False
    fp = footer.paragraphs[0]
    fp.text = ""
    fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
    fr = fp.add_run("—  ")
    fr.font.size = Pt(8)
    fr.font.color.rgb = MUTED
    add_page_number(fp)
    fr2 = fp.add_run("  —")
    fr2.font.size = Pt(8)
    fr2.font.color.rgb = MUTED

    return doc, raw_lines, toc_items


def add_front_matter(doc, toc_items):
    # Page 2
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(30)
    run = p.add_run("КРОНА")
    run.font.name = "Segoe UI"
    run.font.size = Pt(11)
    run.bold = True
    run.font.color.rgb = EMERALD
    p.paragraph_format.space_after = Pt(6)

    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(6)
    run = p.add_run("Подробный разбор кода")
    run.font.name = "Georgia"
    run.font.size = Pt(32)
    run.font.color.rgb = FOREST

    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(18)
    run = p.add_run("Учебный веб-сервис питомника деревьев на ASP.NET Core 8 MVC")
    run.font.name = "Segoe UI"
    run.font.size = Pt(12)
    run.font.color.rgb = MUTED

    p = doc.add_paragraph()
    r = p.add_run()
    r.add_break(WD_BREAK.LINE)
    set_paragraph_border(p, color="176A4F", size="12", side="left")

    intro = (
        "Этот документ объясняет, как устроен проект: от точки входа Program.cs и DI-контейнера "
        "до Razor-разметки, CSS-сеток и JavaScript-функций. Для C#-кода разобраны каждая строка "
        "или логическая группа строк, для интерфейса — каждый блок и каждая функция."
    )
    p = doc.add_paragraph(style="Body Text KB")
    add_inline(p, intro)
    p.paragraph_format.space_after = Pt(12)

    meta_rows = [
        ["Проект", "КРОНА — интернет-магазин взрослых деревьев"],
        ["Стек", "C# · ASP.NET Core 8 MVC · Razor · HTML/CSS/JS · JSON"],
        ["Репозиторий", "github.com/4sqc4/Aspnetsda"],
        ["Документ", "Версия 1.0 · декабрь 2026"],
        ["Аудитория", "Студенты, начинающие ASP.NET-разработчики, проверяющие проект"],
    ]
    table = doc.add_table(rows=len(meta_rows), cols=2)
    table.style = "Table Grid"
    table.autofit = True
    for i, (key, value) in enumerate(meta_rows):
        c0, c1 = table.rows[i].cells
        c0.text = ""
        c1.text = ""
        p0 = c0.paragraphs[0]
        p1 = c1.paragraphs[0]
        p0.paragraph_format.space_before = Pt(2)
        p0.paragraph_format.space_after = Pt(2)
        p1.paragraph_format.space_before = Pt(2)
        p1.paragraph_format.space_after = Pt(2)
        r0 = p0.add_run(key)
        r0.bold = True
        r0.font.size = Pt(8.6)
        r0.font.color.rgb = FOREST
        r1 = p1.add_run(value)
        r1.font.size = Pt(8.6)
        set_cell_shading(c0, "F2F0E6")
    doc.add_paragraph().paragraph_format.space_after = Pt(2)

    # TOC
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(6)
    run = p.add_run("Содержание")
    run.font.name = "Georgia"
    run.font.size = Pt(20)
    run.font.color.rgb = FOREST

    for item in toc_items:
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(1.5)
        p.paragraph_format.line_spacing = 1.1
        p.paragraph_format.left_indent = Cm(0.2)
        run = p.add_run(item)
        run.font.name = "Segoe UI"
        run.font.size = Pt(9.2)
        run.font.color.rgb = RGBColor(0x30, 0x4A, 0x3B)

    doc.add_page_break()


# ---------------------------------------------------------------------------
# Markdown parser
# ---------------------------------------------------------------------------
def flush_paragraph(doc, buffer):
    if not buffer:
        return
    text = " ".join(part.strip() for part in buffer).strip()
    if text:
        add_paragraph(doc, text)
    buffer.clear()


def parse_markdown(doc, lines):
    i = 0
    # Start from the "Как читать" section: the cover/front matter already has a title.
    start = 0
    for idx, line in enumerate(lines):
        if line.startswith("## Как читать"):
            start = idx
            break
    lines = lines[start:]

    buffer = []
    while i < len(lines):
        line = lines[i]
        stripped = line.strip()

        if stripped == "":
            flush_paragraph(doc, buffer)
            i += 1
            continue

        if stripped == "---":
            flush_paragraph(doc, buffer)
            i += 1
            continue

        if stripped.startswith("```"):
            flush_paragraph(doc, buffer)
            language = stripped[3:].strip()
            code_lines = []
            i += 1
            while i < len(lines) and not lines[i].strip().startswith("```"):
                code_lines.append(lines[i])
                i += 1
            i += 1
            add_code_block(doc, "\n".join(code_lines))
            continue

        heading_match = re.match(r"^(#{1,4})\s+(.*)$", line)
        if heading_match:
            flush_paragraph(doc, buffer)
            level = len(heading_match.group(1))
            add_heading(doc, heading_match.group(2), level)
            i += 1
            continue

        if stripped.startswith("|") and i + 1 < len(lines) and re.match(r"^\|?[\s:|-]+\|?$", lines[i + 1].strip()):
            flush_paragraph(doc, buffer)
            rows = []
            header = [cell.strip() for cell in stripped.strip("|").split("|")]
            rows.append(header)
            i += 2
            while i < len(lines) and lines[i].strip().startswith("|"):
                row = [cell.strip() for cell in lines[i].strip().strip("|").split("|")]
                rows.append(row)
                i += 1
            add_table(doc, rows)
            continue

        if stripped.startswith("- "):
            flush_paragraph(doc, buffer)
            items = []
            while i < len(lines) and lines[i].strip().startswith("- "):
                items.append(lines[i].strip()[2:].strip())
                i += 1
            add_bullets(doc, items, numbered=False)
            continue

        if re.match(r"^\d+\.\s+", stripped):
            flush_paragraph(doc, buffer)
            items = []
            while i < len(lines) and re.match(r"^\d+\.\s+", lines[i].strip()):
                items.append(re.sub(r"^\d+\.\s+", "", lines[i].strip()))
                i += 1
            add_bullets(doc, items, numbered=True)
            continue

        if stripped.startswith(">"):
            flush_paragraph(doc, buffer)
            quote_lines = []
            while i < len(lines) and lines[i].strip().startswith(">"):
                quote_lines.append(lines[i].strip()[1:].strip())
                i += 1
            add_quote(doc, " ".join(quote_lines))
            continue

        buffer.append(line)
        i += 1

    flush_paragraph(doc, buffer)


def main():
    make_cover()
    doc, raw_lines, toc_items = setup_document()
    add_front_matter(doc, toc_items)
    parse_markdown(doc, raw_lines)
    doc.save(OUT_DOCX)
    print("docx:", OUT_DOCX, OUT_DOCX.stat().st_size)


if __name__ == "__main__":
    main()
