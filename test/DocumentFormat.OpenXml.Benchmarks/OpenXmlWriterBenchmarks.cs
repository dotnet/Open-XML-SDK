// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using DocumentFormat.OpenXml.Spreadsheet;
using System.IO;

namespace DocumentFormat.OpenXml.Benchmarks;

/// <summary>
/// Benchmarks the forward-only <see cref="OpenXmlWriter.WriteStartElement(OpenXmlElement)"/> path,
/// the documented way to stream large worksheets: a start tag per row and per cell.
/// </summary>
public class OpenXmlWriterBenchmarks
{
    private const int RowCount = 1000;
    private const int CellsPerRow = 10;

    private readonly Row _row = new() { RowIndex = 1, Spans = new ListValue<StringValue> { InnerText = "1:10" } };
    private readonly Cell _cell = new() { CellReference = "A1", DataType = CellValues.Number, StyleIndex = 1 };
    private readonly CellValue _cellValue = new();

    [Benchmark]
    public void WriteStartElement_Rows()
    {
        using var writer = OpenXmlWriter.Create(Stream.Null);
        writer.WriteStartElement(new SheetData());

        for (var row = 0; row < RowCount; row++)
        {
            writer.WriteStartElement(_row);

            for (var cell = 0; cell < CellsPerRow; cell++)
            {
                writer.WriteStartElement(_cell);
                writer.WriteStartElement(_cellValue);
                writer.WriteString("42");
                writer.WriteEndElement();
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }
}
