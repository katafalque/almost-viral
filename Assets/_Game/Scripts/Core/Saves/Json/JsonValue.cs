using System.Collections.Generic;

namespace Game.Core.Saves.Json
{
    /// <summary>
    /// A single node in a hand-rolled JSON tree. Objects preserve insertion order
    /// (a List of pairs + an index dictionary, never a plain Dictionary) because save
    /// formatting tests assert exact key order. See SPEC-save-load.md §3.
    /// </summary>
    public sealed class JsonValue
    {
        public JsonKind Kind { get; }

        private readonly bool _boolValue;
        private readonly double _doubleValue;
        private readonly long _longValue;
        private readonly bool _isIntegerNumber;
        private readonly string _stringValue;
        private readonly List<JsonValue> _arrayItems;
        private readonly List<KeyValuePair<string, JsonValue>> _objectEntries;
        private readonly Dictionary<string, int> _objectIndex;

        private JsonValue(JsonKind kind)
        {
            Kind = kind;
        }

        private JsonValue(bool value)
        {
            Kind = JsonKind.Bool;
            _boolValue = value;
        }

        private JsonValue(string value)
        {
            Kind = JsonKind.String;
            _stringValue = value;
        }

        private JsonValue(double value)
        {
            Kind = JsonKind.Number;
            _doubleValue = value;
            _isIntegerNumber = false;
        }

        private JsonValue(long value)
        {
            Kind = JsonKind.Number;
            _longValue = value;
            _doubleValue = value;
            _isIntegerNumber = true;
        }

        public static readonly JsonValue Null = new JsonValue(JsonKind.Null);

        // JsonValue's fields are readonly, so Object()/Array() get their own ctor path
        // rather than mutating a Kind-only instance after the fact.
        private JsonValue(List<JsonValue> arrayItems)
        {
            Kind = JsonKind.Array;
            _arrayItems = arrayItems;
        }

        private JsonValue(List<KeyValuePair<string, JsonValue>> entries, Dictionary<string, int> index)
        {
            Kind = JsonKind.Object;
            _objectEntries = entries;
            _objectIndex = index;
        }

        public static JsonValue Str(string v) => new JsonValue(v ?? string.Empty);
        public static JsonValue Num(double v) => new JsonValue(v);
        public static JsonValue Int(long v) => new JsonValue(v);
        public static JsonValue Bool(bool v) => new JsonValue(v);

        public bool TryGet(string key, out JsonValue v)
        {
            RequireObject();
            if (_objectIndex.TryGetValue(key, out int idx))
            {
                v = _objectEntries[idx].Value;
                return true;
            }
            v = null;
            return false;
        }

        public JsonValue this[string key]
        {
            get
            {
                RequireObject();
                if (_objectIndex.TryGetValue(key, out int idx)) return _objectEntries[idx].Value;
                throw new SaveFormatException($"Missing key '{key}'.");
            }
            set
            {
                RequireObject();
                if (_objectIndex.TryGetValue(key, out int idx))
                {
                    _objectEntries[idx] = new KeyValuePair<string, JsonValue>(key, value);
                }
                else
                {
                    _objectIndex[key] = _objectEntries.Count;
                    _objectEntries.Add(new KeyValuePair<string, JsonValue>(key, value));
                }
            }
        }

        public bool Remove(string key)
        {
            RequireObject();
            if (!_objectIndex.TryGetValue(key, out int idx)) return false;
            _objectEntries.RemoveAt(idx);
            ReindexObject();
            return true;
        }

        /// <summary>Renames a key in place, preserving its position. False if 'from' is absent.</summary>
        public bool Rename(string from, string to)
        {
            RequireObject();
            if (!_objectIndex.TryGetValue(from, out int idx)) return false;
            if (from == to) return true;

            if (_objectIndex.TryGetValue(to, out int existingIdx))
            {
                _objectEntries.RemoveAt(existingIdx);
                if (existingIdx < idx) idx--;
            }

            _objectEntries[idx] = new KeyValuePair<string, JsonValue>(to, _objectEntries[idx].Value);
            ReindexObject();
            return true;
        }

        private void ReindexObject()
        {
            _objectIndex.Clear();
            for (int i = 0; i < _objectEntries.Count; i++)
            {
                _objectIndex[_objectEntries[i].Key] = i;
            }
        }

        public IReadOnlyList<JsonValue> Items
        {
            get
            {
                RequireArray();
                return _arrayItems;
            }
        }

        public void Add(JsonValue v)
        {
            RequireArray();
            _arrayItems.Add(v);
        }

        public IReadOnlyList<string> Keys
        {
            get
            {
                RequireObject();
                var keys = new List<string>(_objectEntries.Count);
                foreach (KeyValuePair<string, JsonValue> kv in _objectEntries) keys.Add(kv.Key);
                return keys;
            }
        }

        public int AsInt()
        {
            long l = AsLong();
            if (l < int.MinValue || l > int.MaxValue)
            {
                throw new SaveFormatException($"Number {l} is out of Int32 range.");
            }
            return (int)l;
        }

        public long AsLong()
        {
            RequireNumber();
            if (_isIntegerNumber) return _longValue;

            double d = _doubleValue;
            if (double.IsNaN(d) || double.IsInfinity(d) || d != System.Math.Floor(d))
            {
                throw new SaveFormatException($"Number {d} is not integral.");
            }
            if (d < long.MinValue || d > long.MaxValue)
            {
                throw new SaveFormatException($"Number {d} is out of Int64 range.");
            }
            return (long)d;
        }

        public double AsDouble()
        {
            RequireNumber();
            return _isIntegerNumber ? (double)_longValue : _doubleValue;
        }

        public string AsString()
        {
            if (Kind != JsonKind.String)
            {
                throw new SaveFormatException($"Expected string, found {Kind}.");
            }
            return _stringValue;
        }

        public bool AsBool()
        {
            if (Kind != JsonKind.Bool)
            {
                throw new SaveFormatException($"Expected bool, found {Kind}.");
            }
            return _boolValue;
        }

        // --- Internal formatting accessors used only by JsonWriter (same assembly). ---
        internal bool IsIntegerNumber => _isIntegerNumber;
        internal long RawLong => _longValue;
        internal double RawDouble => _doubleValue;
        internal bool RawBool => _boolValue;
        internal string RawString => _stringValue;

        private void RequireObject()
        {
            if (Kind != JsonKind.Object)
            {
                throw new SaveFormatException($"Expected object, found {Kind}.");
            }
        }

        private void RequireArray()
        {
            if (Kind != JsonKind.Array)
            {
                throw new SaveFormatException($"Expected array, found {Kind}.");
            }
        }

        private void RequireNumber()
        {
            if (Kind != JsonKind.Number)
            {
                throw new SaveFormatException($"Expected number, found {Kind}.");
            }
        }

        public static JsonValue Object() => new JsonValue(new List<KeyValuePair<string, JsonValue>>(), new Dictionary<string, int>());
        public static JsonValue Array() => new JsonValue(new List<JsonValue>());
    }
}
