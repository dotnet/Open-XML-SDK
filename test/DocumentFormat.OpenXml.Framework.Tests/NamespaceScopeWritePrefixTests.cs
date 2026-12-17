// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace DocumentFormat.OpenXml.Framework.Tests
{
    public class NamespaceScopeWritePrefixTests
    {
        private const string S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        [Fact]
        public void ATypedElementUnderADefaultNamespaceIsWrittenUnprefixed()
        {
            var output = Write(writer =>
            {
                writer.WriteStartElement(string.Empty, "worksheet", S);
                new MergeCells().WriteTo(writer);
                writer.WriteEndElement();
            });

            Assert.Equal("<worksheet xmlns=\"" + S + "\"><mergeCells /></worksheet>", output);
        }

        [Fact]
        public void ANestedPrefixDeclarationWinsOverTheDefaultNamespace()
        {
            var sheetData = new SheetData(new Row());
            sheetData.AddNamespaceDeclaration("x", S);

            var output = Write(writer =>
            {
                writer.WriteStartElement(string.Empty, "worksheet", S);
                sheetData.WriteTo(writer);
                writer.WriteEndElement();
            });

            Assert.Equal(
                "<worksheet xmlns=\"" + S + "\"><x:sheetData xmlns:x=\"" + S + "\"><x:row /></x:sheetData></worksheet>",
                output);
        }

        [Fact]
        public void ADeclarationOnAnAncestorWriterElementWinsOverTheDefaultNamespace()
        {
            var output = Write(writer =>
            {
                writer.WriteStartElement(string.Empty, "worksheet", S);
                writer.WriteStartElement("x", "extLst", S);
                new MergeCells().WriteTo(writer);
                writer.WriteEndElement();
                writer.WriteEndElement();
            });

            Assert.Equal(
                "<worksheet xmlns=\"" + S + "\"><x:extLst xmlns:x=\"" + S + "\"><x:mergeCells /></x:extLst></worksheet>",
                output);
        }

        [Fact]
        public void WithNoBindingInScopeTheBuiltInPrefixIsDeclared()
        {
            var output = Write(writer => new MergeCells().WriteTo(writer));

            Assert.Equal("<x:mergeCells xmlns:x=\"" + S + "\" />", output);
        }

        [Fact]
        public void AWordElementUnderADefaultNamespaceKeepsItsQualifiedAttributePrefix()
        {
            var paragraph = new Paragraph { RsidParagraphProperties = "00AB12CD" };

            var output = Write(writer =>
            {
                writer.WriteStartElement(string.Empty, "body", W);
                paragraph.WriteTo(writer);
                writer.WriteEndElement();
            });

            Assert.StartsWith("<body xmlns=\"" + W + "\"><p ", output, StringComparison.Ordinal);
            Assert.Contains(" w:rsidP=\"00AB12CD\"", output, StringComparison.Ordinal);

            var child = Assert.Single(XElement.Parse(output).Elements());

            Assert.Equal(XName.Get("p", W), child.Name);
            Assert.Equal("00AB12CD", (string?)child.Attribute(XName.Get("rsidP", W)));
        }

        [Fact]
        public void AnElementThatRedeclaresTheDefaultNamespaceIsWrittenWithTheBuiltInPrefix()
        {
            var mergeCells = new MergeCells
            {
                NamespaceDeclField = new List<KeyValuePair<string, string>> { new(string.Empty, "urn:other") },
            };

            var output = Write(writer =>
            {
                writer.WriteStartElement(string.Empty, "worksheet", S);
                mergeCells.WriteTo(writer);
                writer.WriteEndElement();
            });

            var root = XElement.Parse(output);
            var child = Assert.Single(root.Elements());

            Assert.Equal(XName.Get("mergeCells", S), child.Name);
            Assert.Equal("x", child.GetPrefixOfNamespace(S));
        }

        private static string Write(Action<XmlWriter> write)
        {
            using var stringWriter = new StringWriter();

            using (var writer = XmlWriter.Create(stringWriter, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                write(writer);
            }

            return stringWriter.ToString();
        }
    }
}
