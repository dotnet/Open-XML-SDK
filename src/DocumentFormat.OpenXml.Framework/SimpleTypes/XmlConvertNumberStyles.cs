// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace DocumentFormat.OpenXml
{
    /// <summary>
    /// The <see cref="NumberStyles"/> that <see cref="System.Xml.XmlConvert"/> passes to the numeric
    /// <c>Parse</c> methods (with <see cref="NumberFormatInfo.InvariantInfo"/>). Used to implement
    /// <c>TryParse</c> overrides that accept exactly what the corresponding <c>XmlConvert.ToXxx</c> accepts,
    /// without throwing and catching an exception for malformed input.
    /// </summary>
    internal static class XmlConvertNumberStyles
    {
        /// <summary>
        /// Styles used by <c>XmlConvert.ToByte</c>, <c>ToUInt16</c>, <c>ToUInt32</c> and <c>ToUInt64</c>, which do not allow a sign.
        /// </summary>
        public const NumberStyles UnsignedInteger = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;

        /// <summary>
        /// Styles used by <c>XmlConvert.ToSByte</c>, <c>ToInt16</c>, <c>ToInt32</c> and <c>ToInt64</c>.
        /// </summary>
        public const NumberStyles Integer = UnsignedInteger | NumberStyles.AllowLeadingSign;

        /// <summary>
        /// Styles used by <c>XmlConvert.ToDecimal</c>.
        /// </summary>
        public const NumberStyles Decimal = Integer | NumberStyles.AllowDecimalPoint;
    }
}
