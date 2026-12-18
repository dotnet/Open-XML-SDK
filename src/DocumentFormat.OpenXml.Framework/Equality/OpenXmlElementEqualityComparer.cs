// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using DocumentFormat.OpenXml.Framework;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace DocumentFormat.OpenXml
{
    internal sealed class OpenXmlElementEqualityComparer : IEqualityComparer<OpenXmlElement>
    {
        /// <summary>
        /// Gets the options regulating how equality is defined.
        /// </summary>
        internal OpenXmlElementEqualityOptions Options { get; }

        internal OpenXmlElementEqualityComparer(OpenXmlElementEqualityOptions options)
        {
            this.Options = options;
        }

        /// <summary>
        /// Determines equality for two given <see cref="OpenXmlElement"/>.
        /// </summary>
        /// <param name="x">First object.</param>
        /// <param name="y">Second object.</param>
        /// <returns></returns>
        public bool Equals(OpenXmlElement? x, OpenXmlElement? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x == null || y == null)
            {
                return false;
            }

            if (x.GetType() != y.GetType())
            {
                return false;
            }

            if (!this.CheckAndEquateSpecialOptions(x, y))
            {
                return false;
            }

            if (x.HasChildren != y.HasChildren)
            {
                return false;
            }

            if (!OpenXmlElementEqualityComparer.PrefixAndQNameEqual(x, y, this.Options))
            {
                return false;
            }

            if (x is OpenXmlLeafTextElement)
            {
                if (!string.Equals(x.InnerText, y.InnerText, StringComparison.Ordinal))
                {
                    return false;
                }
            }
            else if (x is OpenXmlUnknownElement unknownX)
            {
                if (!string.Equals(unknownX.Text, ((OpenXmlUnknownElement)y).Text, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            if (x.HasChildren)
            {
                // DEVNOTE: Do not refactor this to use "simpler" for construct.
                // The indexer on ChildElement walks the linked list for each operation,
                // not maintaining state so it turns into a O(n^2) operation.
                OpenXmlElementList.Enumerator tChilds = x.ChildElements.GetEnumerator();
                OpenXmlElementList.Enumerator oChilds = y.ChildElements.GetEnumerator();

                int e1 = 0, e2 = 0;
                while (OpenXmlElementEqualityComparer.MoveNextAndTrackCount(ref tChilds, ref oChilds, ref e1, ref e2))
                {
                    if (!this.Equals(tChilds.Current, oChilds.Current))
                    {
                        return false;
                    }
                }

                // Different amount of children.
                if (e1 != e2)
                {
                    return false;
                }
            }

            for (int i = 0; i < x.ParsedState.Attributes.Length; i++)
            {
                var first = x.ParsedState.Attributes[i].Value;
                var second = y.ParsedState.Attributes[i].Value;

                if (first == null || second == null)
                {
                    if (first != second)
                    {
                        return false;
                    }

                    continue;
                }

                if (!AttributeValueEquals(first, second))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Compares two attribute values without throwing for values whose text cannot be parsed.
        /// Values with identical text are equal; otherwise valid values are compared by their typed value.
        /// <see cref="ListValue{T}"/> has no value equality, so it is compared by text only.
        /// </summary>
        private static bool AttributeValueEquals(OpenXmlSimpleType first, OpenXmlSimpleType second)
        {
            if (string.Equals(first.InnerText, second.InnerText, StringComparison.Ordinal))
            {
                return true;
            }

            return HasValueEquality(first) && first.IsValid && second.IsValid && first.Equals(second);
        }

        /// <summary>
        /// Hash code consistent with <see cref="AttributeValueEquals"/>: valid values hash by typed value,
        /// everything else by text.
        /// </summary>
        private static int AttributeValueHashCode(OpenXmlSimpleType value)
        {
            if (HasValueEquality(value) && value.IsValid)
            {
                return value.GetHashCode();
            }

            return StringComparer.Ordinal.GetHashCode(value.InnerText ?? string.Empty);
        }

        private static bool HasValueEquality(OpenXmlSimpleType value) => value is not System.Collections.IEnumerable;

        /// <summary>
        /// Handles checking of all options that changes the behavior of equality based on options in <see cref="OpenXmlElementEqualityOptions"/>.
        /// </summary>
        private bool CheckAndEquateSpecialOptions(OpenXmlElement x, OpenXmlElement y)
        {
            if (!this.Options.RequireParsed)
            {
                if (!x.XmlParsed && !y.XmlParsed)
                {
                    return string.Equals(x.RawOuterXml, y.RawOuterXml, StringComparison.Ordinal);
                }
            }

            x.MakeSureParsed();
            y.MakeSureParsed();

            if (this.Options.IncludeExtendedAttributes)
            {
                if (x.ExtendedAttributes == null != (y.ExtendedAttributes == null))
                {
                    return false;
                }

                if (x.ExtendedAttributes != null && y.ExtendedAttributes != null)
                {
                    using var xe = x.ExtendedAttributes.GetEnumerator();
                    using var ye = y.ExtendedAttributes.GetEnumerator();

                    while (true)
                    {
                        var xMoved = xe.MoveNext();
                        var yMoved = ye.MoveNext();

                        if (xMoved != yMoved)
                        {
                            return false; // different count
                        }

                        if (!xMoved)
                        {
                            break; // both exhausted
                        }

                        if (!xe.Current.Equals(ye.Current))
                        {
                            return false;
                        }
                    }
                }
            }

            if (this.Options.IncludeMCAttributes)
            {
                if (x.MCAttributes == null != (y.MCAttributes == null) || (x.MCAttributes != null && !x.MCAttributes.Equals(y.MCAttributes)))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Calculates a hashcode based on the given <see cref="OpenXmlElement"/> object.
        /// </summary>
        /// <param name="obj">The object to get a hashcode for.</param>
        /// <returns></returns>
        public int GetHashCode([DisallowNull] OpenXmlElement obj)
        {
            if (obj == null)
            {
                return 0;
            }

            var hc = default(HashCode);

            if (this.Options.IncludeMCAttributes)
            {
                hc.Add(obj.MCAttributes);
            }

            for (int i = 0; i < obj.ParsedState.Attributes.Length; i++)
            {
                var value = obj.ParsedState.Attributes[i].Value;
                if (value != null)
                {
                    hc.Add(AttributeValueHashCode(value));
                }
            }

            if (obj is OpenXmlUnknownElement unknown)
            {
                hc.Add(unknown.NamespaceUri, StringComparer.Ordinal);
                hc.Add(unknown.LocalName, StringComparer.Ordinal);
                hc.Add(unknown.Text, StringComparer.Ordinal);
            }

            if (this.Options.IncludeExtendedAttributes)
            {
                foreach (OpenXmlAttribute attr in obj.ExtendedAttributes)
                {
                    hc.Add(attr);
                }
            }

            if (obj.HasChildren)
            {
                foreach (OpenXmlElement child in obj.ChildElements)
                {
                    hc.Add(child, this);
                }
            }

            return hc.ToHashCode();
        }

        private static bool PrefixAndQNameEqual(OpenXmlElement x, OpenXmlElement y, OpenXmlElementEqualityOptions options)
        {
            string turi;
            string ouri;

            if (x is OpenXmlUnknownElement)
            {
                // Unknown elements share metadata, so compare the names they were created or parsed with.
                turi = x.NamespaceUri;
                ouri = y.NamespaceUri;

                if (!string.Equals(turi, ouri, StringComparison.Ordinal)
                    || !string.Equals(x.LocalName, y.LocalName, StringComparison.Ordinal))
                {
                    return false;
                }
            }
            else
            {
                OpenXmlQualifiedName tQName = x.ParsedState.Metadata.Type.Name;
                OpenXmlQualifiedName oQName = y.ParsedState.Metadata.Type.Name;

                if (!tQName.Equals(oQName))
                {
                    return false;
                }

                turi = tQName.Namespace.Uri;
                ouri = oQName.Namespace.Uri;
            }

            if (options.SkipPrefixComparison)
            {
                return true;
            }

            var tPrefix = x.LookupPrefixLocal(turi);
            var oPrefix = y.LookupPrefixLocal(ouri);

            if (string.IsNullOrEmpty(tPrefix))
            {
               tPrefix = x.Features.GetNamespaceResolver().LookupPrefix(turi);
            }

            if (string.IsNullOrEmpty(oPrefix))
            {
                oPrefix = y.Features.GetNamespaceResolver().LookupPrefix(ouri);
            }

            return string.Equals(tPrefix, oPrefix, StringComparison.Ordinal);
        }

        private static bool MoveNextAndTrackCount(ref OpenXmlElementList.Enumerator e1, ref OpenXmlElementList.Enumerator e2, ref int e1ctr, ref int e2ctr)
        {
            if (e1.MoveNext())
            {
                e1ctr++;
                if (e2.MoveNext())
                {
                    e2ctr++;
                    return true;
                }
            }
            else if (e2.MoveNext())
            {
                e2ctr++;
            }

            return false;
        }
    }
}
