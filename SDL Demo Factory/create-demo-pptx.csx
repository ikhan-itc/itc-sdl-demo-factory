#r "nuget: DocumentFormat.OpenXml, 3.0.2"

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using DocumentFormat.OpenXml.Drawing;
using D = DocumentFormat.OpenXml.Drawing;

var outputPath = @"f:\ITC\SDL-WBS\DemoFactory.Api\wwwroot\demo\DemoFactory.pptx";
Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outputPath)!);

var slides = new[]
{
    new { Title = "Demo Factory Overview", Bullets = new[] { "Automated narration", "Cue-based animations", "Real-time sync" }, Notes = "Welcome to Demo Factory, the automated narration engine for enterprise presentations." },
    new { Title = "Architecture", Bullets = new[] { "Azure TTS integration", "Dataverse storage", "OpenXML processing" }, Notes = "Our architecture leverages Azure Speech Services combined with Dataverse for persistent timing storage." },
    new { Title = "Pipeline Flow", Bullets = new[] { "Script extraction", "SSML generation", "Timing synchronization" }, Notes = "The pipeline processes each slide through six stages from script to final video output." },
};

using var pres = PresentationDocument.Create(outputPath, PresentationDocumentType.Presentation);

// Presentation part
var presPart = pres.AddPresentationPart();
presPart.Presentation = new Presentation(
    new SlideIdList(),
    new SlideSize { Cx = 9144000, Cy = 6858000 },
    new NotesSize { Cx = 6858000, Cy = 9144000 });

// Slide layout + master (minimal)
var slideMasterPart = presPart.AddNewPart<SlideMasterPart>();
var slideLayoutPart = slideMasterPart.AddNewPart<SlideLayoutPart>();

slideLayoutPart.SlideLayout = new SlideLayout(new CommonSlideData(new ShapeTree(
    new NonVisualGroupShapeProperties(
        new NonVisualDrawingProperties { Id = 1, Name = "" },
        new NonVisualGroupShapeDrawingProperties(),
        new ApplicationNonVisualDrawingProperties()),
    new GroupShapeProperties(new D.TransformGroup()))));
slideLayoutPart.SlideLayout.Save();

slideMasterPart.SlideMaster = new SlideMaster(new CommonSlideData(new ShapeTree(
    new NonVisualGroupShapeProperties(
        new NonVisualDrawingProperties { Id = 1, Name = "" },
        new NonVisualGroupShapeDrawingProperties(),
        new ApplicationNonVisualDrawingProperties()),
    new GroupShapeProperties(new D.TransformGroup()))));
slideMasterPart.SlideMaster.Save();

// Theme
var themePart = slideMasterPart.AddNewPart<ThemePart>();
themePart.Theme = new D.Theme(new D.ThemeElements(
    new D.ColorScheme(
        new D.Dark1Color(new D.SystemColor { Val = D.SystemColorValues.WindowText }),
        new D.Light1Color(new D.SystemColor { Val = D.SystemColorValues.Window }),
        new D.Dark2Color(new D.RgbColorModelHex { Val = "1F497D" }),
        new D.Light2Color(new D.RgbColorModelHex { Val = "EEECE1" }),
        new D.Accent1Color(new D.RgbColorModelHex { Val = "0078D4" }),
        new D.Accent2Color(new D.RgbColorModelHex { Val = "107C10" }),
        new D.Accent3Color(new D.RgbColorModelHex { Val = "FF8C00" }),
        new D.Accent4Color(new D.RgbColorModelHex { Val = "D13438" }),
        new D.Accent5Color(new D.RgbColorModelHex { Val = "5C2D91" }),
        new D.Accent6Color(new D.RgbColorModelHex { Val = "008272" }),
        new D.Hyperlink(new D.RgbColorModelHex { Val = "0563C1" }),
        new D.FollowedHyperlinkColor(new D.RgbColorModelHex { Val = "954F72" })
    ) { Name = "DemoFactory" },
    new D.FontScheme(
        new D.MajorFont(new D.LatinFont { Typeface = "Segoe UI" }),
        new D.MinorFont(new D.LatinFont { Typeface = "Segoe UI" })
    ) { Name = "DemoFactory" },
    new D.FormatScheme(
        new D.FillStyleList(new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor })),
        new D.LineStyleList(new D.Outline(new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }))),
        new D.EffectStyleList(new D.EffectStyle(new D.EffectList())),
        new D.BackgroundFillStyleList(new D.SolidFill(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }))
    ) { Name = "DemoFactory" }
)) { Name = "DemoFactory" };
themePart.Theme.Save();

// Master slide ID
presPart.Presentation.SlideMasterIdList = new SlideMasterIdList(
    new SlideMasterIdListEntry { Id = 2147483648, RelationshipId = presPart.GetIdOfPart(slideMasterPart) });

uint slideIdVal = 256;
uint shapeId = 2;

foreach (var s in slides)
{
    var slidePart = presPart.AddNewPart<SlidePart>();
    slidePart.AddPart(slideLayoutPart);

    var spTree = new ShapeTree(
        new NonVisualGroupShapeProperties(
            new NonVisualDrawingProperties { Id = 1, Name = "" },
            new NonVisualGroupShapeDrawingProperties(),
            new ApplicationNonVisualDrawingProperties()),
        new GroupShapeProperties(new D.TransformGroup()));

    // Title shape
    spTree.Append(CreateTextShape(shapeId++, "title", s.Title, 457200, 274638, 8229600, 1143000, 2800, true));

    // Bullet shapes
    int y = 1600200;
    int bulletNum = 1;
    foreach (var bullet in s.Bullets)
    {
        spTree.Append(CreateTextShape(shapeId++, $"point{bulletNum}", $"• {bullet}", 457200, y, 8229600, 400000, 1800, false));
        y += 500000;
        bulletNum++;
    }

    slidePart.Slide = new Slide(new CommonSlideData(spTree));

    // Speaker notes
    var notesPart = slidePart.AddNewPart<NotesSlidePart>();
    var notesSpTree = new ShapeTree(
        new NonVisualGroupShapeProperties(
            new NonVisualDrawingProperties { Id = 1, Name = "" },
            new NonVisualGroupShapeDrawingProperties(),
            new ApplicationNonVisualDrawingProperties()),
        new GroupShapeProperties(new D.TransformGroup()));
    notesSpTree.Append(CreateTextShape(shapeId++, "notes", s.Notes, 0, 0, 6858000, 3086100, 1200, false));
    notesPart.NotesSlide = new NotesSlide(new CommonSlideData(notesSpTree));
    notesPart.NotesSlide.Save();

    slidePart.Slide.Save();

    presPart.Presentation.SlideIdList!.Append(
        new SlideId { Id = slideIdVal++, RelationshipId = presPart.GetIdOfPart(slidePart) });
}

presPart.Presentation.Save();
Console.WriteLine($"Created demo PPTX at: {outputPath}");

static Shape CreateTextShape(uint id, string name, string text, int x, int y, int cx, int cy, int fontSize, bool bold)
{
    return new Shape(
        new NonVisualShapeProperties(
            new NonVisualDrawingProperties { Id = id, Name = name },
            new NonVisualShapeDrawingProperties(),
            new ApplicationNonVisualDrawingProperties()),
        new ShapeProperties(
            new D.Transform2D(
                new D.Offset { X = x, Y = y },
                new D.Extents { Cx = cx, Cy = cy })),
        new TextBody(
            new D.BodyProperties(),
            new D.ListStyle(),
            new D.Paragraph(
                new D.Run(
                    new D.RunProperties(
                        new D.SolidFill(new D.RgbColorModelHex { Val = bold ? "0078D4" : "323130" })
                    ) { Language = "en-US", FontSize = fontSize, Bold = bold },
                    new D.Text { Text = text }))));
}
