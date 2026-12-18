// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using DocumentFormat.OpenXml.Wordprocessing;

using Cell = DocumentFormat.OpenXml.Spreadsheet.Cell;
using CellValue = DocumentFormat.OpenXml.Spreadsheet.CellValue;

#nullable enable

namespace DocumentFormat.OpenXml.Benchmarks;

/// <summary>
/// Benchmarks the generated typed child properties (e.g. <see cref="RunProperties.Italic"/>,
/// <see cref="Cell.CellValue"/>). Each get or set walks the schema particle and compares
/// <c>OpenXmlSchemaType</c> values, so the cost of that comparison is paid per child per call.
/// </summary>
public class TypedChildPropertyBenchmarks
{
    private RunProperties _runProperties = null!;
    private Cell _cell = null!;

    [GlobalSetup]
    public void Setup()
    {
        _runProperties = new RunProperties(
            new RunStyle { Val = "Emphasis" },
            new RunFonts { Ascii = "Calibri" },
            new Bold(),
            new Color { Val = "FF0000" },
            new FontSize { Val = "22" });

        _cell = new Cell(new CellValue("42"));
    }

    [Benchmark]
    public Italic? RunProperties_GetAbsentChild() => _runProperties.Italic;

    [Benchmark]
    public FontSize? RunProperties_GetPresentChild() => _runProperties.FontSize;

    [Benchmark]
    public void RunProperties_SetNullChild() => _runProperties.Italic = null;

    [Benchmark]
    public RunProperties RunProperties_BuildWithTypedSetters() => new RunProperties
    {
        RunStyle = new RunStyle { Val = "Emphasis" },
        RunFonts = new RunFonts { Ascii = "Calibri" },
        Bold = new Bold(),
        Italic = new Italic(),
        Color = new Color { Val = "FF0000" },
        FontSize = new FontSize { Val = "22" },
        Underline = new Underline { Val = UnderlineValues.Single },
    };

    [Benchmark]
    public CellValue? Cell_GetCellValue() => _cell.CellValue;
}
