using gestion_de_document.Models;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Font;
using iText.IO.Font.Constants;
using iText.Kernel.Colors;
using iText.Layout.Borders;
using QRCoder;

namespace gestion_de_document.Services;

public class PdfGeneratorService
{
    private readonly IWebHostEnvironment _env;

    public PdfGeneratorService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public string GenerateDocument(DocumentRequest request, string verificationCode)
    {
        var uploadsDir = Path.Combine(_env.WebRootPath, "documents");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"DOC_{request.Id}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
        var filePath = Path.Combine(uploadsDir, fileName);

        using var writer = new PdfWriter(filePath);
        using var pdf = new PdfDocument(writer);
        using var document = new Document(pdf);

        var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
        var normalFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
        var headerColor = new DeviceRgb(0, 51, 102);

        // Header
        document.Add(new Paragraph("UNIVERSITÉ")
            .SetFont(boldFont).SetFontSize(22)
            .SetFontColor(headerColor)
            .SetTextAlignment(TextAlignment.CENTER));

        document.Add(new Paragraph("Direction des Affaires Académiques")
            .SetFont(normalFont).SetFontSize(12)
            .SetTextAlignment(TextAlignment.CENTER)
            .SetMarginBottom(5));

        // Separator
        document.Add(new Paragraph("")
            .SetBorderBottom(new SolidBorder(headerColor, 2))
            .SetMarginBottom(20));

        // Document title
        document.Add(new Paragraph(request.DocumentType.Name.ToUpper())
            .SetFont(boldFont).SetFontSize(18)
            .SetFontColor(headerColor)
            .SetTextAlignment(TextAlignment.CENTER)
            .SetMarginTop(20)
            .SetMarginBottom(30));

        // Reference
        document.Add(new Paragraph($"Réf: {verificationCode}")
            .SetFont(normalFont).SetFontSize(10)
            .SetTextAlignment(TextAlignment.RIGHT)
            .SetMarginBottom(10));

        document.Add(new Paragraph($"Date: {DateTime.Now:dd/MM/yyyy}")
            .SetFont(normalFont).SetFontSize(10)
            .SetTextAlignment(TextAlignment.RIGHT)
            .SetMarginBottom(20));

        // Body
        var user = request.User;
        string roleLabel = user.Role == UserRole.Student ? "l'étudiant(e)" : "l'enseignant(e)";
        string body;

        if (user.Role == UserRole.Student)
        {
            body = $"Le Directeur de l'Université atteste que {roleLabel} :\n\n" +
                   $"Nom et Prénom : {user.Nom} {user.Prenom}\n" +
                   $"Matricule : {user.Matricule ?? "N/A"}\n" +
                   $"Classe : {user.Classe ?? "N/A"}\n" +
                   $"Département : {user.Departement?.Name ?? "N/A"}\n\n" +
                   $"Est bien inscrit(e) au sein de notre établissement pour l'année académique en cours.\n\n" +
                   $"Ce document est délivré à l'intéressé(e) pour servir et valoir ce que de droit.";
        }
        else
        {
            body = $"Le Directeur de l'Université atteste que {roleLabel} :\n\n" +
                   $"Nom et Prénom : {user.Nom} {user.Prenom}\n" +
                   $"Grade : {user.Grade ?? "N/A"}\n" +
                   $"Département : {user.Departement?.Name ?? "N/A"}\n\n" +
                   $"Exerce bien ses fonctions au sein de notre établissement.\n\n" +
                   $"Ce document est délivré à l'intéressé(e) pour servir et valoir ce que de droit.";
        }

        document.Add(new Paragraph(body)
            .SetFont(normalFont).SetFontSize(12)
            .SetTextAlignment(TextAlignment.JUSTIFIED)
            .SetMultipliedLeading(1.8f));

        // Signature
        document.Add(new Paragraph("\n\nLe Directeur")
            .SetFont(boldFont).SetFontSize(12)
            .SetTextAlignment(TextAlignment.RIGHT)
            .SetMarginTop(40));

        document.Add(new Paragraph("Signature et cachet")
            .SetFont(normalFont).SetFontSize(10)
            .SetTextAlignment(TextAlignment.RIGHT));

        // QR Code
        try
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(verificationCode, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            byte[] qrBytes = qrCode.GetGraphic(5);

            var qrImage = iText.IO.Image.ImageDataFactory.Create(qrBytes);
            var image = new Image(qrImage).SetWidth(80).SetHeight(80);

            document.Add(new Paragraph("\nCode de vérification :")
                .SetFont(normalFont).SetFontSize(8)
                .SetTextAlignment(TextAlignment.LEFT)
                .SetMarginTop(20));
            document.Add(image);
        }
        catch
        {
            // QR code generation failed, skip it
        }

        document.Close();
        return $"/documents/{fileName}";
    }
}
