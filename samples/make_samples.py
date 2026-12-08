"""Builds the demo documents in this folder.

Every company, person and account number here is made up.
Run from the samples folder:  pip install reportlab pillow  then  python make_samples.py
"""

from decimal import Decimal, ROUND_HALF_UP

from PIL import Image, ImageDraw, ImageFont
from reportlab.lib.pagesizes import letter
from reportlab.pdfgen import canvas

FOOTER = "SAMPLE DOCUMENT FOR DEMOS. Not a real company or account."


def money(value):
    return f"{value:,.2f}"


def cents(value):
    return Decimal(value).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)


# ---------- invoices ----------

def invoice_pdf(path, vendor, address, number, date, bill_to, items, subtotal, tax_label, tax, total, note=None):
    pdf = canvas.Canvas(path, pagesize=letter)
    width, height = letter

    pdf.setFont("Helvetica-Bold", 20)
    pdf.drawString(50, height - 60, vendor)
    pdf.setFont("Helvetica", 10)
    for i, line in enumerate(address):
        pdf.drawString(50, height - 78 - i * 13, line)

    pdf.setFont("Helvetica-Bold", 16)
    pdf.drawRightString(width - 50, height - 60, "INVOICE")
    pdf.setFont("Helvetica", 10)
    pdf.drawRightString(width - 50, height - 78, f"Invoice number: {number}")
    pdf.drawRightString(width - 50, height - 91, f"Date: {date}")

    pdf.setFont("Helvetica-Bold", 10)
    pdf.drawString(50, height - 150, "Bill to")
    pdf.setFont("Helvetica", 10)
    for i, line in enumerate(bill_to):
        pdf.drawString(50, height - 164 - i * 13, line)

    y = height - 240
    pdf.setFont("Helvetica-Bold", 10)
    pdf.drawString(50, y, "Description")
    pdf.drawRightString(380, y, "Qty")
    pdf.drawRightString(460, y, "Unit price")
    pdf.drawRightString(width - 50, y, "Amount")
    pdf.line(50, y - 6, width - 50, y - 6)

    pdf.setFont("Helvetica", 10)
    for description, qty, unit in items:
        y -= 20
        pdf.drawString(50, y, description)
        pdf.drawRightString(380, y, str(qty))
        pdf.drawRightString(460, y, money(unit))
        pdf.drawRightString(width - 50, y, money(cents(qty * unit)))

    y -= 30
    pdf.line(330, y + 14, width - 50, y + 14)
    for label, value in [("Subtotal", subtotal), (tax_label, tax), ("Total due (CAD)", total)]:
        pdf.setFont("Helvetica-Bold" if label.startswith("Total") else "Helvetica", 10)
        pdf.drawString(340, y, label)
        pdf.drawRightString(width - 50, y, money(value))
        y -= 16

    if note:
        pdf.setFont("Helvetica-Oblique", 10)
        pdf.drawString(50, y - 30, note)

    pdf.setFont("Helvetica", 8)
    pdf.drawString(50, 40, "Payment due within 30 days. HST registration 000000000 RT0001.")
    pdf.drawString(50, 28, FOOTER)
    pdf.save()


def make_invoices():
    maplewood_items = [
        ("Copy paper, 10 ream case", 4, Decimal("42.50")),
        ("Toner cartridge, black", 2, Decimal("89.99")),
        ("Sticky notes, 12 pack", 10, Decimal("3.25")),
    ]
    subtotal = sum(cents(q * u) for _, q, u in maplewood_items)
    hst = cents(subtotal * Decimal("0.13"))
    args = dict(
        vendor="Maplewood Paper Co.",
        address=["88 Fictional Ave, Unit 4", "Toronto, ON  M0M 0M0"],
        number="MW-1042",
        bill_to=["Lakeshore Design Studio", "12 Example St", "Toronto, ON  M0M 0M1"],
        items=maplewood_items,
        subtotal=subtotal,
        tax_label="HST 13%",
        tax=hst,
        total=subtotal + hst,
    )

    # 1. Clean invoice, every check passes.
    invoice_pdf("maplewood-invoice.pdf", date="2026-03-14", **args)

    # 2. The same invoice sent again as a reminder, so it shows up as a duplicate.
    invoice_pdf("maplewood-invoice-reminder.pdf", date="2026-04-14",
                note="Reminder: this invoice is now past due.", **args)

    # 3. Line items add to 603.00 but the subtotal says 630.00, and only 5% tax was charged.
    harbour_items = [
        ("Website hosting, 12 months", 12, Decimal("25.00")),
        ("Domain renewal", 1, Decimal("18.00")),
        ("Support hours", 3, Decimal("95.00")),
    ]
    wrong_subtotal = Decimal("630.00")
    gst = cents(wrong_subtotal * Decimal("0.05"))
    invoice_pdf(
        "harbourline-invoice.pdf",
        vendor="Harbourline Web Services",
        address=["1 Placeholder Quay", "Hamilton, ON  L0L 0L0"],
        number="HWS-2207",
        date="2026-04-02",
        bill_to=["Lakeshore Design Studio", "12 Example St", "Toronto, ON  M0M 0M1"],
        items=harbour_items,
        subtotal=wrong_subtotal,
        tax_label="GST 5%",
        tax=gst,
        total=wrong_subtotal + gst,
    )


# ---------- bank statements ----------

def statement_pdf(path, period, opening, transactions, closing_override=None):
    pdf = canvas.Canvas(path, pagesize=letter)
    width, height = letter

    pdf.setFont("Helvetica-Bold", 18)
    pdf.drawString(50, height - 60, "Pinecrest Community Bank")
    pdf.setFont("Helvetica", 10)
    pdf.drawString(50, height - 78, "Chequing account statement")
    pdf.drawString(50, height - 104, "Account holder: Jordan Example")
    pdf.drawString(50, height - 117, "Account: 12345-003-7654321")
    pdf.drawRightString(width - 50, height - 104, f"Statement period: {period[0]} to {period[1]}")

    closing = opening + sum(amount for _, _, amount in transactions)
    if closing_override is not None:
        closing = closing_override

    pdf.setFont("Helvetica-Bold", 10)
    pdf.drawString(50, height - 150, f"Opening balance: {money(opening)}")
    pdf.drawRightString(width - 50, height - 150, f"Closing balance: {money(closing)}")

    y = height - 190
    pdf.drawString(50, y, "Date")
    pdf.drawString(130, y, "Description")
    pdf.drawRightString(440, y, "Withdrawals")
    pdf.drawRightString(width - 50, y, "Deposits")
    pdf.line(50, y - 6, width - 50, y - 6)

    pdf.setFont("Helvetica", 10)
    for date, description, amount in transactions:
        y -= 19
        pdf.drawString(50, y, date)
        pdf.drawString(130, y, description)
        if amount < 0:
            pdf.drawRightString(440, y, money(-amount))
        else:
            pdf.drawRightString(width - 50, y, money(amount))

    pdf.setFont("Helvetica", 8)
    pdf.drawString(50, 28, FOOTER)
    pdf.save()


def make_statements():
    D = Decimal
    april = [
        ("2026-04-01", "Payroll Deposit Lakeshore Design", D("2850.00")),
        ("2026-04-02", "Rent Payment Birchwood Apartments", D("-1650.00")),
        ("2026-04-04", "Corner Grocery Market", D("-86.42")),
        ("2026-04-06", "Presto Transit Reload", D("-50.00")),
        ("2026-04-08", "Northside Hydro", D("-74.18")),
        ("2026-04-10", "Bluefin Cafe", D("-12.75")),
        ("2026-04-12", "Streamly Monthly Plan", D("-16.99")),
        ("2026-04-15", "Payroll Deposit Lakeshore Design", D("2850.00")),
        ("2026-04-16", "Riverbend Auto Used Vehicle", D("-6200.00")),
        ("2026-04-18", "Corner Grocery Market", D("-112.30")),
        ("2026-04-21", "Lakeside Bowling Lanes", D("-38.00")),
        ("2026-04-24", "Interac e-Transfer Sent", D("-200.00")),
        ("2026-04-27", "Monthly Account Fee", D("-4.95")),
        ("2026-04-29", "Willow Pharmacy", D("-23.60")),
    ]
    # 4. Balances add up, but one large car purchase goes over the default limit.
    statement_pdf("pinecrest-statement-april.pdf", ("2026-04-01", "2026-04-30"), D("3250.00"), april)

    may = [
        ("2026-05-01", "Payroll Deposit Lakeshore Design", D("2850.00")),
        ("2026-05-02", "Rent Payment Birchwood Apartments", D("-1650.00")),
        ("2026-05-05", "Corner Grocery Market", D("-94.10")),
        ("2026-05-09", "Northside Hydro", D("-68.40")),
        ("2026-05-14", "Bluefin Cafe", D("-9.50")),
        ("2026-05-20", "Lakeside Bowling Lanes", D("-38.00")),
    ]
    opening_may = D("3250.00") + sum(a for _, _, a in april)
    correct = opening_may + sum(a for _, _, a in may)
    # 5. The printed closing balance is 100.00 higher than the transactions allow.
    statement_pdf("pinecrest-statement-may.pdf", ("2026-05-01", "2026-05-31"), opening_may, may,
                  closing_override=correct + D("100.00"))


# ---------- receipts (images) ----------

def receipt_image(store, lines, items, subtotal, hst, total, number):
    font = ImageFont.truetype("cour.ttf", 22)
    bold = ImageFont.truetype("courbd.ttf", 26)
    image = Image.new("RGB", (560, 820), "white")
    draw = ImageDraw.Draw(image)

    y = 30
    draw.text((280, y), store, font=bold, fill="black", anchor="mt")
    for line in lines:
        y += 34
        draw.text((280, y), line, font=font, fill="black", anchor="mt")

    y += 60
    draw.text((30, y), f"Receipt #{number}", font=font, fill="black")
    y += 30
    draw.text((30, y), "Date: 2026-04-10  12:41", font=font, fill="black")
    y += 40
    draw.line((30, y, 530, y), fill="black", width=2)

    for description, amount in items:
        y += 36
        draw.text((30, y), description, font=font, fill="black")
        draw.text((530, y), money(amount), font=font, fill="black", anchor="ra")

    y += 50
    draw.line((30, y, 530, y), fill="black", width=2)
    for label, value in [("Subtotal", subtotal), ("HST 13%", hst), ("TOTAL", total)]:
        y += 36
        draw.text((30, y), label, font=bold if label == "TOTAL" else font, fill="black")
        draw.text((530, y), money(value), font=bold if label == "TOTAL" else font, fill="black", anchor="ra")

    y += 70
    draw.text((280, y), "Paid by debit. Thank you!", font=font, fill="black", anchor="mt")
    draw.text((280, 780), "SAMPLE ONLY - not a real store", font=ImageFont.truetype("cour.ttf", 16), fill="gray", anchor="mt")
    return image


def make_receipts():
    D = Decimal

    # 6. A clean cafe receipt as a PNG.
    items = [("2 x Oat latte", D("10.50")), ("Blueberry muffin", D("3.75"))]
    subtotal = sum(a for _, a in items)
    hst = cents(subtotal * D("0.13"))
    receipt_image("BLUEFIN CAFE", ["404 Sample Rd", "Toronto ON"], items, subtotal, hst, subtotal + hst, "004817") \
        .save("bluefin-cafe-receipt.png")

    # 7. A "scanned" hardware receipt: a slightly tilted grey photo inside a PDF with no text layer.
    #    The total has an addition mistake (54.19 is correct, 55.19 is printed).
    items = [("Wood screws 100pk", D("8.99")), ("Paint roller kit", D("14.99")),
             ("Painter's tape x2", D("11.98")), ("Drop cloth", D("12.00"))]
    subtotal = sum(a for _, a in items)
    hst = cents(subtotal * D("0.13"))
    scan = receipt_image("CEDAR LANE HARDWARE", ["7 Imaginary Blvd", "Oakville ON"], items,
                         subtotal, hst, subtotal + hst + D("1.00"), "HW-55102")
    background = Image.new("RGB", (640, 900), (232, 230, 226))
    background.paste(scan.rotate(1.5, expand=False, fillcolor=(232, 230, 226)), (40, 40))
    background.save("cedar-hardware-receipt-scan.pdf", "PDF", resolution=100, quality=85)


if __name__ == "__main__":
    make_invoices()
    make_statements()
    make_receipts()
    print("Sample documents written.")
