// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Xml;
using Xunit;

namespace DocumentFormat.OpenXml.Tests.SimpleTypes
{
    /// <summary>
    /// The numeric simple values implement an exception-free TryParse (used by <c>HasValue</c> and validation)
    /// that must accept exactly what the corresponding <see cref="XmlConvert"/> method used by <c>Value</c> accepts.
    /// </summary>
    public class NumericTryParseParityTests
    {
        private static readonly string[] Inputs =
        [
            "0", "1", "-1", "+1", "-0", "+0", "127", "128", "-128", "-129", "255", "256",
            "32767", "32768", "-32768", "-32769", "65535", "65536",
            "2147483647", "2147483648", "-2147483648", "-2147483649", "4294967295", "4294967296",
            "9223372036854775807", "9223372036854775808", "-9223372036854775808", "18446744073709551615", "18446744073709551616",
            " 12", "12 ", " 12 ", "\t12\r\n", "\v12", "\f12", "\u00A012", "12\u00A0",
            "1.0", "1.5", ".5", "5.", "-1.5", "1e3", "1E3", "0x10", "1,000", "1 000", "--1", "+-1", "- 1",
            "\u22121", "\u0661", "12pt", "auto", "NaN", "INF", string.Empty, " ",
            "79228162514264337593543950335", "79228162514264337593543950336", "0.0000000000000000000000000001",
        ];

        public static IEnumerable<object[]> Cases()
        {
            foreach (var input in Inputs)
            {
                yield return new object[] { input };
            }
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void ByteValue(string input) => AssertParity(input, XmlConvert.ToByte, _ => new ByteValue { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void SByteValue(string input) => AssertParity(input, XmlConvert.ToSByte, _ => new SByteValue { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void Int16Value(string input) => AssertParity(input, XmlConvert.ToInt16, _ => new Int16Value { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void Int32Value(string input) => AssertParity(input, XmlConvert.ToInt32, _ => new Int32Value { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void Int64Value(string input) => AssertParity(input, XmlConvert.ToInt64, _ => new Int64Value { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void IntegerValue(string input) => AssertParity(input, XmlConvert.ToInt64, _ => new IntegerValue { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void UInt16Value(string input) => AssertParity(input, XmlConvert.ToUInt16, _ => new UInt16Value { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void UInt32Value(string input) => AssertParity(input, XmlConvert.ToUInt32, _ => new UInt32Value { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void UInt64Value(string input) => AssertParity(input, XmlConvert.ToUInt64, _ => new UInt64Value { InnerText = _ });

        [Theory]
        [MemberData(nameof(Cases))]
        public void DecimalValue(string input) => AssertParity(input, XmlConvert.ToDecimal, _ => new DecimalValue { InnerText = _ });

        private static void AssertParity<T>(string input, Func<string, T> xmlConvert, Func<string, OpenXmlSimpleValue<T>> create)
            where T : struct
        {
            T? expected;

            try
            {
                expected = xmlConvert(input);
            }
            catch (FormatException)
            {
                expected = null;
            }
            catch (OverflowException)
            {
                expected = null;
            }

            var value = create(input);

            Assert.Equal(expected.HasValue, value.HasValue);

            if (expected.HasValue)
            {
                Assert.Equal(expected.Value, value.Value);
            }
        }
    }
}
