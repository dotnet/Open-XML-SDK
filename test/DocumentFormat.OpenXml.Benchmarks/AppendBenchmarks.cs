// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DocumentFormat.OpenXml.Benchmarks;

/// <summary>
/// Benchmarks <see cref="OpenXmlElement.Append(OpenXmlElement[])"/> called with a single element,
/// the common shape when building documents child by child.
/// </summary>
public class AppendBenchmarks
{
    private readonly Text _text = new("text");

    [Benchmark]
    public Run Append_Single()
    {
        var run = new Run();
        run.Append(_text);
        _text.Remove();
        return run;
    }

    [Benchmark]
    public Body Append_HundredParagraphs_OneAtATime()
    {
        var body = new Body();

        for (var i = 0; i < 100; i++)
        {
            var run = new Run();
            run.Append(new Text("text"));

            var paragraph = new Paragraph();
            paragraph.Append(run);

            body.Append(paragraph);
        }

        return body;
    }
}
