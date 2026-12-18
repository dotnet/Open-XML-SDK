// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;

namespace DocumentFormat.OpenXml.Benchmarks;

/// <summary>
/// Benchmarks <see cref="OpenXmlSimpleValue{T}.HasValue"/> on numeric simple values. A failed parse is
/// not cached, so a malformed attribute value (common in documents produced by third-party writers)
/// is reparsed on every check.
/// </summary>
public class SimpleValueParseBenchmarks
{
    private readonly Int32Value _malformedInt32 = new() { InnerText = "12pt" };
    private readonly UInt32Value _malformedUInt32 = new() { InnerText = "-1" };
    private readonly Int64Value _malformedInt64 = new() { InnerText = "auto" };

    [Benchmark]
    public bool Int32_Malformed_HasValue() => _malformedInt32.HasValue;

    [Benchmark]
    public bool UInt32_Malformed_HasValue() => _malformedUInt32.HasValue;

    [Benchmark]
    public bool Int64_Malformed_HasValue() => _malformedInt64.HasValue;

    [Benchmark]
    public bool Int32_WellFormed_HasValue() => new Int32Value { InnerText = "1440" }.HasValue;
}
