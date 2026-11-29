// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.IO;
using System.Xml;

namespace DocumentFormat.OpenXml.Features;

internal sealed class SanitizingXmlWriterFactoryFeature : IXmlWriterFactoryFeature
{
    private readonly IXmlWriterFactoryFeature _inner;

    public SanitizingXmlWriterFactoryFeature(IXmlWriterFactoryFeature inner)
    {
        _inner = inner;
    }

    public XmlWriter Create(Stream stream, XmlWriterSettings? settings)
        => new SanitizingXmlWriter(_inner.Create(stream, settings));

    public XmlWriter Create(TextWriter textWriter, XmlWriterSettings? settings)
        => new SanitizingXmlWriter(_inner.Create(textWriter, settings));
}
