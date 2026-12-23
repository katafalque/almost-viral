using System;
using Game.Core.Saves.Json;
using NUnit.Framework;

namespace Game.Tests
{
    public class JsonCodecTests
    {
        // Spec test 20: Json_RoundTripsEdgeValues.
        [Test]
        public void Json_RoundTripsEdgeValues()
        {
            JsonValue root = JsonValue.Object();
            root["emptyStr"] = JsonValue.Str("");
            root["escapes"] = JsonValue.Str("quote\"back\\slash\nnewline\ttab");
            root["emoji"] = JsonValue.Str("emoji 🎬"); // 🎬
            root["zero"] = JsonValue.Num(0.0);
            root["negZero"] = JsonValue.Num(-0.0);
            root["tiny"] = JsonValue.Num(1e-300);
            root["maxDouble"] = JsonValue.Num(double.MaxValue);
            root["minInt"] = JsonValue.Int(int.MinValue);
            root["emptyArray"] = JsonValue.Array();
            root["emptyObject"] = JsonValue.Object();

            string text = JsonWriter.Write(root, pretty: true);
            JsonValue roundTripped = JsonParser.Parse(text);

            AssertStructurallyEqual(root, roundTripped);
        }

        [TestCase("{a:1}")]
        [TestCase("[1,]")]
        [TestCase("{\"a\":NaN}")]
        [TestCase("{} trailing")]
        public void Parse_RejectsMalformedInput_ThrowsSaveFormatException(string malformed)
        {
            Assert.Throws<SaveFormatException>(() => JsonParser.Parse(malformed));
        }

        private static void AssertStructurallyEqual(JsonValue a, JsonValue b)
        {
            Assert.AreEqual(a.Kind, b.Kind);
            switch (a.Kind)
            {
                case JsonKind.Null:
                    return;
                case JsonKind.Bool:
                    Assert.AreEqual(a.AsBool(), b.AsBool());
                    return;
                case JsonKind.String:
                    Assert.AreEqual(a.AsString(), b.AsString());
                    return;
                case JsonKind.Number:
                    Assert.AreEqual(
                        BitConverter.DoubleToInt64Bits(a.AsDouble()),
                        BitConverter.DoubleToInt64Bits(b.AsDouble()));
                    return;
                case JsonKind.Array:
                    Assert.AreEqual(a.Items.Count, b.Items.Count);
                    for (int i = 0; i < a.Items.Count; i++)
                    {
                        AssertStructurallyEqual(a.Items[i], b.Items[i]);
                    }
                    return;
                case JsonKind.Object:
                    Assert.AreEqual(a.Keys.Count, b.Keys.Count);
                    foreach (string key in a.Keys)
                    {
                        Assert.IsTrue(b.TryGet(key, out JsonValue bVal), $"Missing key '{key}' after round-trip.");
                        AssertStructurallyEqual(a[key], bVal);
                    }
                    return;
            }
        }
    }
}
