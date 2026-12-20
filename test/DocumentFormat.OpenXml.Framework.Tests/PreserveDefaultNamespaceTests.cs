// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace DocumentFormat.OpenXml.Framework.Tests
{
    public class PreserveDefaultNamespaceTests
    {
        private const string S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string X14 = "http://schemas.microsoft.com/office/spreadsheetml/2009/9/main";
        private const string Vendor = "urn:vendor";
        private const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";
        private const string Reset = "<worksheet xmlns=\"" + S + "\" xmlns:v=\"" + Vendor + "\" xmlns:xsi=\"" + Xsi + "\"><sheetData/>"
            + "<extLst><ext uri=\"{1}\"><v:item xmlns=\"\" xsi:type=\"Thing\"/><item xmlns=\"\"/></ext></extLst></worksheet>";

        private const string Sheet = "<worksheet xmlns=\"" + S + "\"><sheetData/></worksheet>";
        private const string Slicer = "<slicerCacheDefinition xmlns=\"" + X14 + "\" xmlns:x=\"" + S + "\" name=\"Slicer_A\" sourceName=\"A\"><extLst><x:ext uri=\"{1}\"/></extLst></slicerCacheDefinition>";

        [Fact]
        public void TheFlagIsOffByDefaultAndCopied()
        {
            Assert.False(new OpenSettings().PreserveDefaultNamespace);
            Assert.True(new OpenSettings { PreserveDefaultNamespace = true }.PreserveDefaultNamespace);
        }

        [Fact]
        public void WithTheFlagAnExcelShapedPartIsSavedUnchanged()
        {
            var saved = RoundTripWorksheet(Sheet, preserve: true, edit: null);

            Assert.Equal("<worksheet xmlns=\"" + S + "\"><sheetData /></worksheet>", saved);
        }

        [Fact]
        public void WithTheFlagATypedChildAddedToTheRootIsWrittenUnprefixed()
        {
            var saved = RoundTripWorksheet(Sheet, preserve: true, worksheet => worksheet.Append(new MergeCells()));

            Assert.Equal("<worksheet xmlns=\"" + S + "\"><sheetData /><mergeCells /></worksheet>", saved);
            Assert.DoesNotContain("xmlns:x", saved, StringComparison.Ordinal);
        }

        [Fact]
        public void WithTheFlagTheDefaultIsReportedAsADeclaration()
        {
            using var document = OpenWorksheetDocument(Sheet, preserve: true, out var worksheetPart);

            Assert.Contains(new System.Collections.Generic.KeyValuePair<string, string>(string.Empty, S), worksheetPart.Worksheet!.NamespaceDeclarations);
            Assert.Equal("x", worksheetPart.Worksheet!.Prefix);
        }

        [Fact]
        public void WithTheFlagACopyThroughAReaderAndThePartWriterIsUnprefixed()
        {
            using var document = OpenWorksheetDocument(Sheet, preserve: true, out var worksheetPart);
            worksheetPart.Worksheet!.Append(new MergeCells());

            using var stream = new MemoryStream();

            using (var reader = OpenXmlReader.Create(worksheetPart.Worksheet!))
            using (var writer = new OpenXmlPartWriter(stream))
            {
                while (reader.Read())
                {
                    if (reader.IsStartElement)
                    {
                        writer.WriteStartElement(reader);
                    }
                    else if (reader.IsEndElement)
                    {
                        writer.WriteEndElement();
                    }
                }
            }

            var copied = Encoding.UTF8.GetString(stream.ToArray());

            Assert.EndsWith("<worksheet xmlns=\"" + S + "\"><sheetData /><mergeCells /></worksheet>", copied, StringComparison.Ordinal);
            Assert.DoesNotContain("xmlns:x", copied, StringComparison.Ordinal);
        }

        [Fact]
        public void WithTheFlagASlicerCacheKeepsItsDefaultAndPrefixedNamespaces()
        {
            var saved = RoundTripPart<SlicerCachePart>(Slicer, preserve: true, part =>
            {
                part.SlicerCacheDefinition!.Append(new DocumentFormat.OpenXml.Spreadsheet.ExtensionList());
                return string.Empty;
            });

            Assert.Equal(
                "<slicerCacheDefinition xmlns=\"" + X14 + "\" xmlns:x=\"" + S + "\" name=\"Slicer_A\" sourceName=\"A\">"
                + "<extLst><x:ext uri=\"{1}\" /></extLst><x:extLst /></slicerCacheDefinition>",
                saved.Saved);
        }

        [Fact]
        public void WithTheFlagASlicerCacheIsSavedUnchanged()
        {
            var saved = RoundTripPart<SlicerCachePart>(Slicer, preserve: true, part => string.Empty);

            Assert.Equal(
                "<slicerCacheDefinition xmlns=\"" + X14 + "\" xmlns:x=\"" + S + "\" name=\"Slicer_A\" sourceName=\"A\">"
                + "<extLst><x:ext uri=\"{1}\" /></extLst></slicerCacheDefinition>",
                saved.Saved);
        }

        [Fact]
        public void WithTheFlagADefaultNamespaceResetSurvivesARoundTrip()
        {
            var saved = XElement.Parse(RoundTripWorksheet(Reset, preserve: true, edit: null));
            var vendorItem = saved.Descendants(XName.Get("item", Vendor)).Single();
            var plainItem = saved.Descendants(XName.Get("item")).Single();

            Assert.Equal(XNamespace.None, vendorItem.GetDefaultNamespace());
            Assert.Equal("Thing", (string?)vendorItem.Attribute(XName.Get("type", Xsi)));
            Assert.Equal(XNamespace.None, plainItem.GetDefaultNamespace());
            Assert.Equal(XNamespace.Get(S), saved.GetDefaultNamespace());
        }

        [Fact]
        public void WithTheFlagAResetIsReportedAsAnEmptyDefaultDeclarationThatEndsTheLookup()
        {
            using var document = OpenWorksheetDocument(Reset, preserve: true, out var worksheetPart);

            var worksheet = worksheetPart.Worksheet!;
            var vendorItem = worksheet.Descendants<OpenXmlUnknownElement>().Single(e => e.LocalName == "item" && e.NamespaceUri == Vendor);
            var clone = vendorItem.CloneNode(deep: true);

            Assert.Contains(new KeyValuePair<string, string>(string.Empty, string.Empty), vendorItem.NamespaceDeclarations);
            Assert.Contains(new KeyValuePair<string, string>(string.Empty, string.Empty), clone.NamespaceDeclarations);
            Assert.Null(vendorItem.LookupNamespace(string.Empty));
            Assert.Equal(S, worksheet.LookupNamespace(string.Empty));
        }

        [Fact]
        public void WithTheFlagATypedElementThatResetsTheDefaultIsWrittenWithAPrefix()
        {
            var saved = RoundTripWorksheet(
                "<s:worksheet xmlns:s=\"" + S + "\" xmlns=\"" + S + "\"><s:sheetData xmlns=\"\"/></s:worksheet>",
                preserve: true,
                edit: null);

            var sheetData = XElement.Parse(saved).Elements().Single();

            Assert.Equal(XName.Get("sheetData", S), sheetData.Name);
            Assert.Equal(XNamespace.None, sheetData.GetDefaultNamespace());
        }

        [Fact]
        public void WithoutTheFlagAResetIsDroppedAsBefore()
        {
            using var document = OpenWorksheetDocument(Reset, preserve: false, out var worksheetPart);

            var vendorItem = worksheetPart.Worksheet!.Descendants<OpenXmlUnknownElement>().Single(e => e.LocalName == "item" && e.NamespaceUri == Vendor);

            Assert.Empty(vendorItem.NamespaceDeclarations);
        }

        [Fact]
        public void WithoutTheFlagAnExcelShapedPartIsSavedWithTheBuiltInPrefix()
        {
            var saved = RoundTripWorksheet(Sheet, preserve: false, edit: null);

            Assert.Equal("<x:worksheet xmlns:x=\"" + S + "\"><x:sheetData /></x:worksheet>", saved);
        }

        [Fact]
        public void WithoutTheFlagAnEditedExcelShapedPartIsSavedWithTheBuiltInPrefix()
        {
            var saved = RoundTripWorksheet(Sheet, preserve: false, worksheet => worksheet.Append(new MergeCells()));

            Assert.Equal("<x:worksheet xmlns:x=\"" + S + "\"><x:sheetData /><x:mergeCells /></x:worksheet>", saved);
        }

        [Fact]
        public void AnElementParsedFromAStringKeepsTodaysBehaviour()
        {
            var worksheet = new Worksheet(Sheet);

            Assert.Empty(worksheet.NamespaceDeclarations);
            Assert.Equal("<x:worksheet xmlns:x=\"" + S + "\"><x:sheetData /></x:worksheet>", worksheet.OuterXml);
        }

        private static string RoundTripWorksheet(string xml, bool preserve, Action<Worksheet>? edit)
        {
            return RoundTripPart<WorksheetPart>(xml, preserve, part =>
            {
                edit?.Invoke(part.Worksheet!);
                return string.Empty;
            }).Saved;
        }

        private static (string Saved, string Result) RoundTripPart<TPart>(string xml, bool preserve, Func<TPart, string> edit)
            where TPart : OpenXmlPart, IFixedContentTypePart
        {
            using var stream = new MemoryStream();
            var uri = default(Uri);

            using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
            {
                var workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                var part = workbookPart.AddNewPart<TPart>();
                uri = part.Uri;

                using var partStream = part.GetStream(FileMode.Create);
                var bytes = new UTF8Encoding(false).GetBytes(xml);
                partStream.Write(bytes, 0, bytes.Length);
            }

            var result = string.Empty;

            using (var document = SpreadsheetDocument.Open(stream, true, new OpenSettings { PreserveDefaultNamespace = preserve }))
            {
                var part = document.WorkbookPart!.GetPartsOfType<TPart>().Single();

                result = edit(part);

                RootOf(part).Save();
            }

            using var reopened = SpreadsheetDocument.Open(stream, false);
            using var saved = reopened.WorkbookPart!.GetPartsOfType<TPart>().Single().GetStream();
            using var reader = new StreamReader(saved, Encoding.UTF8);

            return (Regex.Replace(reader.ReadToEnd().TrimStart('﻿'), @"^<\?xml[^>]*\?>\s*", string.Empty), result);
        }

        private static OpenXmlPartRootElement RootOf(OpenXmlPart part) => part switch
        {
            WorksheetPart w => w.Worksheet!,
            SlicerCachePart s => s.SlicerCacheDefinition!,
            _ => throw new NotSupportedException(),
        };

        private static SpreadsheetDocument OpenWorksheetDocument(string xml, bool preserve, out WorksheetPart worksheetPart)
        {
            var stream = new MemoryStream();

            using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
            {
                var workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new Workbook();

                using var partStream = workbookPart.AddNewPart<WorksheetPart>().GetStream(FileMode.Create);
                var bytes = new UTF8Encoding(false).GetBytes(xml);
                partStream.Write(bytes, 0, bytes.Length);
            }

            var opened = SpreadsheetDocument.Open(stream, true, new OpenSettings { PreserveDefaultNamespace = preserve });

            worksheetPart = opened.WorkbookPart!.WorksheetParts.Single();

            return opened;
        }
    }
}
