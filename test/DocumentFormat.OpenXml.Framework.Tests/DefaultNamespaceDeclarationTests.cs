// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
#if FEATURE_ASYNC_SAX_XML
using System.Threading.Tasks;
#endif
using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace DocumentFormat.OpenXml.Framework.Tests
{
    public class DefaultNamespaceDeclarationTests
    {
        private const string S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        private const string Vendor = "urn:vendor";
        private const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";

        [Fact]
        public void ARootWithNoDeclarationsIsWrittenWithTheBuiltInPrefix()
        {
            var worksheet = new Worksheet(new SheetData());

            Assert.Equal("<x:worksheet xmlns:x=\"" + S + "\"><x:sheetData /></x:worksheet>", worksheet.OuterXml);
        }

        [Fact]
        public void ARootThatDeclaresTheDefaultNamespaceIsWrittenUnprefixedByEveryWritePath()
        {
            const string Expected = "<worksheet xmlns=\"" + S + "\"><sheetData /><mergeCells /></worksheet>";

            Assert.Equal(Expected, NewDefaultWorksheet().OuterXml);
            Assert.Equal(Expected, WriteWithPlainWriter(NewDefaultWorksheet()));
            Assert.Equal(Expected, SaveToStream(NewDefaultWorksheet()));
            Assert.Equal(Expected, WriteElementThroughPartWriter(NewDefaultWorksheet()));
            Assert.Equal(Expected, SaveToPart(NewDefaultWorksheet()));
        }

        [Fact]
        public void ThePartWriterAgreesWithWriteToForEachStartElement()
        {
            var xml = Strip(WriteThroughPartWriter(writer =>
            {
                var worksheet = new Worksheet();
                worksheet.AddNamespaceDeclaration(string.Empty, S);

                writer.WriteStartElement(worksheet);
                writer.WriteStartElement(new SheetData());
                writer.WriteEndElement();
                writer.WriteElement(new MergeCells());
                writer.WriteEndElement();
            }));

            Assert.Equal("<worksheet xmlns=\"" + S + "\"><sheetData /><mergeCells /></worksheet>", xml);
        }

        [Fact]
        public void ThePartWriterWritesAChildStartElementWithTheDefaultNamespaceInScopeUnprefixed()
        {
            var xml = Strip(WriteThroughPartWriter(writer =>
            {
                writer.WriteStartElement(new Worksheet(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, S) });
                writer.WriteStartElement(new SheetData());
                writer.WriteEndElement();
                writer.WriteEndElement();
            }));

            Assert.Equal("<worksheet xmlns=\"" + S + "\"><sheetData /></worksheet>", xml);
        }

        [Fact]
        public void ThePartWriterKeepsThePrefixAnUnparsedElementDeclares()
        {
            var xml = Strip(WriteThroughPartWriter(writer =>
            {
                writer.WriteStartElement(new Paragraph("<z:p xmlns:z=\"" + W + "\"/>"));
                writer.WriteEndElement();
            }));

            Assert.Equal("<z:p xmlns:z=\"" + W + "\" />", xml);
        }

        [Fact]
        public void ThePartWriterKeepsTheExplicitPrefixOfAnUnknownElement()
        {
            var xml = Strip(WriteThroughPartWriter(writer =>
            {
                writer.WriteStartElement(new Worksheet(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, S) });
                writer.WriteStartElement(NewVendorItem());
                writer.WriteEndElement();
                writer.WriteStartElement(NewVendorItem(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>("v", Vendor) });
                writer.WriteEndElement();
                writer.WriteEndElement();
            }));

            AssertVendorItemsKeepTheirPrefix(xml, expectedItems: 2);
        }

        [Fact]
        public void ASuppliedDefaultDeclarationForAnotherNamespaceDoesNotCaptureTheStartTag()
        {
            var xml = Strip(WriteThroughPartWriter(writer =>
            {
                writer.WriteStartElement(new Worksheet(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, S) });
                writer.WriteStartElement(new SheetData(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, "urn:other") });
                writer.WriteEndElement();
                writer.WriteStartElement(new MergeCells(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, "urn:other"), new KeyValuePair<string, string>("s", S) });
                writer.WriteEndElement();
                writer.WriteEndElement();
            }));

            AssertSuppliedDefaultDidNotCapture(xml);
        }

#if FEATURE_ASYNC_SAX_XML
        [Fact]
        public async Task TheAsynchronousPartWriterWritesAChildWithTheDefaultNamespaceInScopeUnprefixed()
        {
            var xml = Strip(await WriteThroughPartWriterAsync(async writer =>
            {
                await writer.WriteStartElementAsync(new Worksheet(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, S) });
                await writer.WriteStartElementAsync(new SheetData());
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync();
            }));

            Assert.Equal("<worksheet xmlns=\"" + S + "\"><sheetData /></worksheet>", xml);
        }

        [Fact]
        public async Task TheAsynchronousPartWriterKeepsTheExplicitPrefixOfAnUnknownElement()
        {
            var xml = Strip(await WriteThroughPartWriterAsync(async writer =>
            {
                await writer.WriteStartElementAsync(new Worksheet(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, S) });
                await writer.WriteStartElementAsync(NewVendorItem());
                await writer.WriteEndElementAsync();
                await writer.WriteStartElementAsync(NewVendorItem(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>("v", Vendor) });
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync();
            }));

            AssertVendorItemsKeepTheirPrefix(xml, expectedItems: 2);
        }

        [Fact]
        public async Task TheAsynchronousPartWriterKeepsThePrefixAnUnparsedElementDeclares()
        {
            var xml = Strip(await WriteThroughPartWriterAsync(async writer =>
            {
                await writer.WriteStartElementAsync(new Paragraph("<z:p xmlns:z=\"" + W + "\"/>"));
                await writer.WriteEndElementAsync();
            }));

            Assert.Equal("<z:p xmlns:z=\"" + W + "\" />", xml);
        }

        [Fact]
        public async Task TheAsynchronousPartWriterDoesNotLetASuppliedDefaultCaptureTheStartTag()
        {
            var xml = Strip(await WriteThroughPartWriterAsync(async writer =>
            {
                await writer.WriteStartElementAsync(new Worksheet(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, S) });
                await writer.WriteStartElementAsync(new SheetData(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, "urn:other") });
                await writer.WriteEndElementAsync();
                await writer.WriteStartElementAsync(new MergeCells(), new List<OpenXmlAttribute>(), new[] { new KeyValuePair<string, string>(string.Empty, "urn:other"), new KeyValuePair<string, string>("s", S) });
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync();
            }));

            AssertSuppliedDefaultDidNotCapture(xml);
        }
#endif

        [Fact]
        public void AWordRootWithTheDefaultNamespaceKeepsItsQualifiedAttributesPrefixed()
        {
            var document = new Document(new Body(new Paragraph { RsidParagraphProperties = "00AB12CD" }));
            document.AddNamespaceDeclaration(string.Empty, W);

            var root = XElement.Parse(document.OuterXml);
            var paragraph = root.Descendants(XName.Get("p", W)).Single();

            Assert.StartsWith("<document xmlns=\"" + W + "\"", document.OuterXml, StringComparison.Ordinal);
            Assert.Contains("<body>", document.OuterXml, StringComparison.Ordinal);
            Assert.Equal("00AB12CD", (string?)paragraph.Attribute(XName.Get("rsidP", W)));
            Assert.Contains(" w:rsidP=\"00AB12CD\"", document.OuterXml, StringComparison.Ordinal);
        }

        [Fact]
        public void PrefixStillReportsTheBuiltInPrefixUnderADefaultDeclaredRoot()
        {
            var worksheet = NewDefaultWorksheet();

            Assert.Equal("x", worksheet.Prefix);
            Assert.Equal("x", worksheet.GetFirstChild<SheetData>()!.Prefix);
            Assert.Null(worksheet.LookupPrefix(S));
            Assert.Equal(S, worksheet.LookupNamespace(string.Empty));
        }

        [Fact]
        public void LookupPrefixSkipsADefaultDeclarationAndFindsALaterPrefix()
        {
            var worksheet = new Worksheet();
            worksheet.AddNamespaceDeclaration(string.Empty, S);
            worksheet.AddNamespaceDeclaration("main", S);

            Assert.Equal("main", worksheet.LookupPrefix(S));
            Assert.Equal("main", worksheet.Prefix);
        }

        [Fact]
        public void TheDefaultNamespaceIsAnOrdinaryDeclaration()
        {
            var worksheet = new Worksheet();

            worksheet.AddNamespaceDeclaration(string.Empty, S);

            Assert.Contains(new KeyValuePair<string, string>(string.Empty, S), worksheet.NamespaceDeclarations);
            Assert.Throws<InvalidOperationException>(() => worksheet.AddNamespaceDeclaration(string.Empty, "urn:other"));

            var clone = (Worksheet)worksheet.CloneNode(deep: true);

            Assert.Contains(new KeyValuePair<string, string>(string.Empty, S), clone.NamespaceDeclarations);
            Assert.StartsWith("<worksheet xmlns=\"" + S + "\"", clone.OuterXml, StringComparison.Ordinal);

            worksheet.RemoveNamespaceDeclaration(string.Empty);

            Assert.Empty(worksheet.NamespaceDeclarations);
            Assert.StartsWith("<x:worksheet", worksheet.OuterXml, StringComparison.Ordinal);
        }

        [Fact]
        public void ADeclarationStillNeedsAPrefixAndAnUri()
        {
            var worksheet = new Worksheet();

            Assert.Throws<ArgumentNullException>(() => worksheet.AddNamespaceDeclaration(null!, S));
            Assert.Throws<ArgumentNullException>(() => worksheet.AddNamespaceDeclaration(string.Empty, null!));
            Assert.Throws<ArgumentNullException>(() => worksheet.AddNamespaceDeclaration(string.Empty, string.Empty));
            Assert.Throws<ArgumentNullException>(() => worksheet.RemoveNamespaceDeclaration(null!));
        }

        [Fact]
        public void ANestedPrefixDeclarationKeepsTheDescendantsPrefixed()
        {
            var sheetData = new SheetData(new Row());
            sheetData.AddNamespaceDeclaration("x", S);

            var worksheet = new Worksheet(sheetData, new MergeCells());
            worksheet.AddNamespaceDeclaration(string.Empty, S);

            var xml = worksheet.OuterXml;

            Assert.Contains("<x:sheetData", xml, StringComparison.Ordinal);
            Assert.Contains("<x:row />", xml, StringComparison.Ordinal);
            Assert.Contains("<mergeCells />", xml, StringComparison.Ordinal);
            Assert.StartsWith("<worksheet xmlns=\"" + S + "\"", xml, StringComparison.Ordinal);
        }

        [Fact]
        public void AnElementWhoseTagDeclaresAnotherDefaultNamespaceIsWrittenWithTheBuiltInPrefix()
        {
            var mergeCells = new MergeCells();
            mergeCells.AddNamespaceDeclaration(string.Empty, "urn:other");

            var xml = WriteWithPlainWriter(mergeCells);
            var element = XElement.Parse(xml);

            Assert.Equal(XName.Get("mergeCells", S), element.Name);
            Assert.Equal("x", element.GetPrefixOfNamespace(S));
            Assert.Equal("urn:other", (string?)element.Attribute("xmlns"));
        }

        [Fact]
        public void ADefaultDeclaredRootDoesNotChangeWhatTheValidatorReports()
        {
            var plain = Validate(declareDefault: false);
            var defaulted = Validate(declareDefault: true);

            Assert.Equal(plain, defaulted);

            static List<string> Validate(bool declareDefault)
            {
                using var stream = new MemoryStream();
                using var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook);

                var workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook(new Sheets(new Sheet { Name = "A", SheetId = 1, Id = "rId1" }));

                var worksheetPart = workbookPart.AddNewPart<WorksheetPart>("rId1");
                var worksheet = new Worksheet(new SheetData(new Row(new Cell { CellReference = "A1", DataType = CellValues.Number, CellValue = new CellValue("bad") }, new MergeCells())));

                if (declareDefault)
                {
                    worksheet.AddNamespaceDeclaration(string.Empty, S);
                }

                worksheetPart.Worksheet = worksheet;

                return new OpenXmlValidator().Validate(worksheetPart)
                    .Select(e => e.Id + "|" + e.Description + "|" + e.Path?.XPath + "|" + e.Node?.LocalName)
                    .ToList();
            }
        }

        private static OpenXmlUnknownElement NewVendorItem()
        {
            var item = new OpenXmlUnknownElement("v", "item", Vendor);
            item.SetAttribute(new OpenXmlAttribute("xsi", "type", Xsi, "v:Thing"));

            return item;
        }

        private static void AssertVendorItemsKeepTheirPrefix(string xml, int expectedItems)
        {
            var items = XElement.Parse(xml).Elements().ToList();

            Assert.Equal(expectedItems, items.Count);

            foreach (var item in items)
            {
                Assert.Equal(XName.Get("item", Vendor), item.Name);
                Assert.Equal(XNamespace.Get(S), item.GetDefaultNamespace());
                Assert.Equal(Vendor, item.GetNamespaceOfPrefix("v")?.NamespaceName);
            }
        }

        private static void AssertSuppliedDefaultDidNotCapture(string xml)
        {
            var children = XElement.Parse(xml).Elements().ToList();

            Assert.Equal(new[] { XName.Get("sheetData", S), XName.Get("mergeCells", S) }, children.Select(e => e.Name));
            Assert.All(children, e => Assert.Equal(XNamespace.Get("urn:other"), e.GetDefaultNamespace()));
            Assert.Contains("<s:mergeCells", xml, StringComparison.Ordinal);
        }

        private static Worksheet NewDefaultWorksheet()
        {
            var worksheet = new Worksheet(new SheetData(), new MergeCells());
            worksheet.AddNamespaceDeclaration(string.Empty, S);

            return worksheet;
        }

        private static string WriteWithPlainWriter(OpenXmlElement element)
        {
            using var stringWriter = new StringWriter();

            using (var writer = XmlWriter.Create(stringWriter, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                element.WriteTo(writer);
            }

            return stringWriter.ToString();
        }

        private static string SaveToStream(Worksheet worksheet)
        {
            using var stream = new MemoryStream();

            worksheet.Save(stream);

            return Strip(Encoding.UTF8.GetString(stream.ToArray()));
        }

        private static string SaveToPart(Worksheet worksheet)
        {
            using var stream = new MemoryStream();

            using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
            {
                var workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                worksheetPart.Worksheet = worksheet;
                worksheetPart.Worksheet.Save();
            }

            using var reopened = SpreadsheetDocument.Open(stream, false);

            using var partStream = reopened.WorkbookPart!.WorksheetParts.Single().GetStream();
            using var reader = new StreamReader(partStream, Encoding.UTF8);

            return Strip(reader.ReadToEnd());
        }

        private static string WriteElementThroughPartWriter(OpenXmlElement element)
            => Strip(WriteThroughPartWriter(writer => writer.WriteElement(element)));

        private static string WriteThroughPartWriter(Action<OpenXmlWriter> write)
        {
            using var stream = new MemoryStream();

            using (var writer = new OpenXmlPartWriter(stream))
            {
                write(writer);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

#if FEATURE_ASYNC_SAX_XML
        private static async Task<string> WriteThroughPartWriterAsync(Func<OpenXmlWriter, Task> write)
        {
            using var stream = new MemoryStream();

            using (var writer = new OpenXmlPartWriter(stream, new OpenXmlPartWriterSettings { Async = true }))
            {
                await write(writer);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }
#endif

        internal static string Strip(string xml)
            => Regex.Replace(xml.TrimStart('﻿'), @"^<\?xml[^>]*\?>\s*", string.Empty);
    }
}
