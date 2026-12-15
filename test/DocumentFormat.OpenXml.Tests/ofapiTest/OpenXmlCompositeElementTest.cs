// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Xunit;

using W = DocumentFormat.OpenXml.Wordprocessing;

namespace DocumentFormat.OpenXml.Tests
{
    /// <summary>
    /// This is a test class for OpenXmlCompositeElementTest and is intended
    /// to contain all OpenXmlCompositeElementTest Unit Tests
    /// </summary>
    public class OpenXmlCompositeElementTest
    {
        /// <summary>
        /// Test the GetElement() / SetElement() in class OpenXmlCompositeElement
        /// </summary>
        [Fact]
        public void CompositeElementGetSetChildrenTest()
        {
            // test case for OpenXmlCompositeType.OneSequence
            RunProperties target = new RunProperties();
            Bold bold = new Bold();
            target.Bold = bold;

            Assert.Same(bold, target.Bold);
            Assert.Same(bold, target.FirstChild);

            Italic italic = new Italic();
            target.AppendChild(italic);
            Assert.Same(bold, target.Bold);
            Assert.Same(italic, target.Italic);
            Assert.Same(italic, target.LastChild);

            OpenXmlMiscNode miscNod = new OpenXmlMiscNode(System.Xml.XmlNodeType.Comment, @"<!-- my comment --> ");
            target.InsertAfter(miscNod, italic);
            Assert.Same(bold, target.Bold);
            Assert.Same(italic, target.Italic);
            Assert.Same(miscNod, target.LastChild);

            Caps caps = new Caps();
            target.Caps = caps;
            Assert.Same(bold, target.Bold);
            Assert.Same(italic, target.Italic);
            Assert.Same(caps, target.Caps);
            Assert.Same(miscNod, target.LastChild);

            Shadow shadow = new Shadow();
            target.InsertAfter(shadow, miscNod);
            Assert.Same(bold, target.Bold);
            Assert.Same(italic, target.Italic);
            Assert.Same(caps, target.Caps);
            Assert.Same(shadow, target.Shadow);
            Assert.Same(shadow, target.LastChild);

            // test case for OpenXmlCompositeType.OneChoice
            FieldChar fieldChar = new FieldChar();

            FieldData fldData = new FieldData();
            fieldChar.FieldData = fldData;
            Assert.Same(fldData, fieldChar.FieldData);

            FormFieldData ffData = new FormFieldData();
            fieldChar.FormFieldData = ffData;
            Assert.Same(ffData, fieldChar.FormFieldData);
            Assert.Null(fieldChar.FieldData);

            miscNod = new OpenXmlMiscNode(System.Xml.XmlNodeType.Comment, @"<!-- OpenXmlCompositeType.OneChoice --> ");
            fieldChar.PrependChild(miscNod);
            Assert.Same(miscNod, fieldChar.FirstChild);
            Assert.Same(ffData, fieldChar.LastChild);
            Assert.Same(ffData, fieldChar.FormFieldData);
            Assert.Null(fieldChar.FieldData);

            NumberingChange numChange = new NumberingChange();
            fieldChar.NumberingChange = numChange;
            Assert.Same(miscNod, fieldChar.FirstChild);
            Assert.Same(numChange, fieldChar.LastChild);
            Assert.Same(numChange, fieldChar.NumberingChange);
            Assert.Null(fieldChar.FieldData);
        }

        /// <summary>
        /// Test the class factory of GraphicObjectData
        /// The schema for CT_GraphicalObjectData is xsd:any without namespace specified
        /// </summary>
        [Fact]
        public void GraphicObjectDataTest()
        {
            string outerXml = "<w:drawing xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\" xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" >" +
                              "<wp:inline distT=\"0\" distB=\"0\" distL=\"0\" distR=\"0\">" +
                              "<a:graphic xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\">" +
                              "<a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/lockedCanvas\">" +
                              "<lc:lockedCanvas xmlns:lc=\"http://schemas.openxmlformats.org/drawingml/2006/lockedCanvas\">" +
                              "<a:sp><a:txSp><a:txBody><a:p><a:r><a:t>Text in drawing.</a:t></a:r></a:p></a:txBody></a:txSp></a:sp>" +
                              "</lc:lockedCanvas></a:graphicData></a:graphic></wp:inline></w:drawing>";

            W.Drawing drawing = new W.Drawing(outerXml);

            Assert.IsType<DocumentFormat.OpenXml.Drawing.Wordprocessing.Inline>(drawing.FirstChild);
            Assert.IsType<DocumentFormat.OpenXml.Drawing.Graphic>(drawing.FirstChild.FirstChild);
            Assert.IsType<DocumentFormat.OpenXml.Drawing.GraphicData>(drawing.FirstChild.FirstChild.FirstChild);
            Assert.IsType<DocumentFormat.OpenXml.Drawing.LockedCanvas.LockedCanvas>(drawing.FirstChild.FirstChild.FirstChild.FirstChild);

            DocumentFormat.OpenXml.Drawing.LockedCanvas.LockedCanvas lockedCanvas = drawing.FirstChild.FirstChild.FirstChild.FirstChild as DocumentFormat.OpenXml.Drawing.LockedCanvas.LockedCanvas;

            Assert.IsType<DocumentFormat.OpenXml.Drawing.Run>(lockedCanvas.FirstChild.FirstChild.FirstChild.FirstChild.FirstChild);

            DocumentFormat.OpenXml.Drawing.Run run = lockedCanvas.FirstChild.FirstChild.FirstChild.FirstChild.FirstChild as DocumentFormat.OpenXml.Drawing.Run;

            Assert.Equal("Text in drawing.", run.Text.Text);
            Assert.Equal("Text in drawing.", run.InnerText);
            Assert.Equal("Text in drawing.", lockedCanvas.InnerText);
            Assert.Equal("Text in drawing.", drawing.InnerText);
        }

        /// <summary>
        /// Test the exception case for OpenXmlCompositeElement.ReplaceChild().
        /// </summary>
        [Fact]
        public void ReplaceChildExceptionTest()
        {
            Assert.Throws<System.InvalidOperationException>(() =>
                {
                    Paragraph p = new Paragraph();
                    ParagraphProperties ppr = p.AppendChild(new ParagraphProperties());
                    var autoSpace = ppr.AppendChild(new AutoSpaceDE());
                    autoSpace.Val = true;

                    var autoSpace2 = new AutoSpaceDE() { Val = false };

                    p.ReplaceChild(autoSpace2, autoSpace);
                });
        }

        /// <summary>
        /// Test the exception case for OpenXmlCompositeElement.RemoveChild().
        /// </summary>
        [Fact]
        public void RemoveChildExceptionTest()
        {
            Assert.Throws<System.InvalidOperationException>(() =>
            {
                Paragraph p = new Paragraph();
                ParagraphProperties ppr = p.AppendChild(new ParagraphProperties());
                var autoSpace = ppr.AppendChild(new AutoSpaceDE());
                autoSpace.Val = true;

                p.RemoveChild(autoSpace);
            });
        }

        /// <summary>
        /// Test the bug case for OpenXmlPartRootElement.
        /// </summary>
        [Fact]
        public void Bug242463Test()
        {
            string tempFile = System.IO.Path.GetTempFileName();

            using (WordprocessingDocument myDoc = WordprocessingDocument.Create(tempFile, WordprocessingDocumentType.Document))
            {
                MainDocumentPart mainPart = myDoc.AddMainDocumentPart();

                string xml = "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p w:rsidR=\"00AB54A4\" w:rsidRDefault=\"00F06412\"><w:r><w:t>Hello World</w:t></w:r></w:p><w:sectPr w:rsidR=\"00AB54A4\" w:rsidSect=\"00801195\"><w:pgSz w:w=\"12240\" w:h=\"15840\" /><w:pgMar w:top=\"1440\" w:right=\"1440\" w:bottom=\"1440\" w:left=\"1440\" w:header=\"720\" w:footer=\"720\" w:gutter=\"0\" /><w:cols w:space=\"720\" /><w:docGrid w:linePitch=\"360\" /></w:sectPr></w:body></w:document>";

                mainPart.Document = new Document(xml);

                // should no exception
                mainPart.Document.Save();
            }

            System.IO.File.Delete(tempFile);
        }

        /// <summary>
        /// Test the bug case for OpenXmlPartRootElement.
        /// </summary>
        [Fact]
        public void Bug225919Test()
        {
            string propertiesXml = "<ap:Properties xmlns:ap=\"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties\">" +
                                        "<ap:TitlesOfParts>" +
                                            "<vt:vector baseType=\"lpstr\" size=\"1\" xmlns:vt=\"http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes\">" +
                                                "<vt:lpstr />" +
                                            "</vt:vector>" +
                                        "</ap:TitlesOfParts>" +
                                    "</ap:Properties>";

            var properties = new DocumentFormat.OpenXml.ExtendedProperties.Properties();
            var property = properties.AppendChild(new DocumentFormat.OpenXml.ExtendedProperties.TitlesOfParts());
            property.VTVector = new DocumentFormat.OpenXml.VariantTypes.VTVector();
            property.VTVector.BaseType = DocumentFormat.OpenXml.VariantTypes.VectorBaseValues.Lpstr;
            property.VTVector.Size = 1;
            property.VTVector.AppendChild(new DocumentFormat.OpenXml.VariantTypes.VTLPSTR());

            Assert.Equal(propertiesXml, properties.OuterXml);

            propertiesXml = "<op:Properties xmlns:op=\"http://schemas.openxmlformats.org/officeDocument/2006/custom-properties\">" +
                            "<op:property fmtid=\"{D5CDD505-2E9C-101B-9397-08002B2CF9AE}\" pid=\"2\" name=\"crap\">" +
                            "<vt:bool xmlns:vt=\"http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes\">true</vt:bool>" +
                            "</op:property>" +
                            "</op:Properties>";

            var customProperties = new DocumentFormat.OpenXml.CustomProperties.Properties();
            var foo = new DocumentFormat.OpenXml.CustomProperties.CustomDocumentProperty();
            foo.Name = "crap";

            // format id is required, i copied this from a Word document.
            foo.FormatId = "{D5CDD505-2E9C-101B-9397-08002B2CF9AE}";

            // property id is required.
            foo.PropertyId = 2;
            foo.VTBool = new DocumentFormat.OpenXml.VariantTypes.VTBool("true");
            customProperties.AppendChild(foo);

            Assert.Equal(propertiesXml, customProperties.OuterXml);

            var clone = customProperties.CloneNode(true);

            Assert.Empty(clone.GetAttributes());
            Assert.Equal(propertiesXml, clone.OuterXml);
        }

        [Fact]
        public void WorksheetElementsAddInRightOrder()
        {
            var ws = new Spreadsheet.Worksheet();

            ws.AppendChild(new Spreadsheet.SheetData());
            ws.SheetViews = new Spreadsheet.SheetViews();

            Assert.Collection(
                ws.ChildElements,
                e => Assert.IsType<Spreadsheet.SheetViews>(e),
                e => Assert.IsType<Spreadsheet.SheetData>(e));
        }

        [Fact]
        public void ChildElementsByIndexFollowEveryChange()
        {
            var body = new Body(Paragraphs("a", "b", "c"));

            AssertIndexMatchesOrder(body, "a", "b", "c");

            body.AppendChild(Paragraph("d"));
            AssertIndexMatchesOrder(body, "a", "b", "c", "d");

            body.PrependChild(Paragraph("z"));
            AssertIndexMatchesOrder(body, "z", "a", "b", "c", "d");

            body.InsertAfter(Paragraph("a2"), body.ChildElements[1]);
            AssertIndexMatchesOrder(body, "z", "a", "a2", "b", "c", "d");

            body.InsertBefore(Paragraph("c0"), body.ChildElements[4]);
            AssertIndexMatchesOrder(body, "z", "a", "a2", "b", "c0", "c", "d");

            body.InsertAt(Paragraph("m"), 3);
            AssertIndexMatchesOrder(body, "z", "a", "a2", "m", "b", "c0", "c", "d");

            body.RemoveChild(body.ChildElements[0]);
            body.RemoveChild(body.ChildElements[6]);
            AssertIndexMatchesOrder(body, "a", "a2", "m", "b", "c0", "c");

            body.ReplaceChild(Paragraph("r"), body.ChildElements[2]);
            AssertIndexMatchesOrder(body, "a", "a2", "r", "b", "c0", "c");

            body.InnerXml = "<w:p xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:r><w:t>x</w:t></w:r></w:p>";
            AssertIndexMatchesOrder(body, "x");

            body.RemoveAllChildren();
            AssertIndexMatchesOrder(body);
        }

        [Fact]
        public void ChildElementsByIndexOfUnparsedElement()
        {
            var body = new Body("<w:body xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:p><w:r><w:t>x</w:t></w:r></w:p><w:p><w:r><w:t>y</w:t></w:r></w:p></w:body>");

            AssertIndexMatchesOrder(body, "x", "y");
        }

        [Fact]
        public void ChildElementsByIndexFromManyThreads()
        {
            var labels = new string[1_000];

            for (var i = 0; i < labels.Length; i++)
            {
                labels[i] = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            var body = new Body(Paragraphs(labels));

            System.Threading.Tasks.Parallel.For(0, 8, thread =>
            {
                var children = body.ChildElements;

                for (var i = labels.Length - 1; i >= 0; i--)
                {
                    Assert.Equal(labels[i], children[i].InnerText);
                }

                Assert.Equal(labels.Length, children.Count);
            });
        }

        private static Paragraph Paragraph(string text) => new(new Run(new Text(text)));

        private static OpenXmlElement[] Paragraphs(params string[] texts)
            => System.Array.ConvertAll(texts, text => (OpenXmlElement)Paragraph(text));

        private static void AssertIndexMatchesOrder(OpenXmlElement parent, params string[] expected)
        {
            var children = parent.ChildElements;

            Assert.Equal(expected.Length, children.Count);

            for (var i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], children[i].InnerText);
            }

            Assert.Throws<System.ArgumentOutOfRangeException>(() => children[expected.Length]);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => children[-1]);
        }
    }
}
