// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO;
using System.Xml;

namespace DocumentFormat.OpenXml.Benchmarks;

/// <summary>
/// Benchmarks <see cref="OpenXmlElement.HasAttributes"/> and the paths that call it
/// (<see cref="OpenXmlElement.GetAttributes"/>, <see cref="OpenXmlElement.WriteTo(XmlWriter)"/>)
/// on newly constructed elements that have no attributes set. Each benchmark constructs fresh
/// elements because the attribute state, once created, is cached on the element.
/// </summary>
public class HasAttributesBenchmarks
{
    [Benchmark]
    public bool NewElement_HasAttributes() => new Paragraph().HasAttributes;

    [Benchmark]
    public int NewElement_GetAttributes() => new Paragraph().GetAttributes().Count;

    [Benchmark]
    public void Build_And_Write_HundredParagraphs()
    {
        var body = new Body();

        for (var i = 0; i < 100; i++)
        {
            body.AppendChild(
                new Paragraph(
                    new Run(
                        new RunProperties(new Bold()),
                        new Text("Bold")),
                    new Run(new Text("Plain"))));
        }

        using var writer = XmlWriter.Create(Stream.Null);
        body.WriteTo(writer);
    }
}
