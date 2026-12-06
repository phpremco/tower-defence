using System.Globalization;
using System.Text;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// One JSON object written piece by piece, for the play log: numbers in the invariant culture, rounded to what an
    /// analysis needs, and text escaped. Small on purpose: the log has a handful of plain fields.
    /// </summary>
    public sealed class JsonLine
    {
        private readonly StringBuilder _text = new StringBuilder(256);
        private bool _first = true;

        public JsonLine()
        {
            _text.Append('{');
        }

        public JsonLine Add(string name, int value) => Raw(name, value.ToString(CultureInfo.InvariantCulture));

        public JsonLine Add(string name, float value, int decimals = 2) => Raw(name, Number(value, decimals));

        public JsonLine Add(string name, bool value) => Raw(name, value ? "true" : "false");

        public JsonLine Add(string name, string value) => Raw(name, Quoted(value));

        /// <summary>A value that is JSON already (a list or an object).</summary>
        public JsonLine Raw(string name, string json)
        {
            if (!_first)
            {
                _text.Append(',');
            }

            _first = false;
            _text.Append(Quoted(name)).Append(':').Append(json);
            return this;
        }

        public override string ToString() => _text + "}";

        public static string Number(float value, int decimals = 2)
        {
            bool real = !float.IsNaN(value) && !float.IsInfinity(value);
            return real ? System.Math.Round(value, decimals).ToString("0.######", CultureInfo.InvariantCulture) : "null";
        }

        public static string Quoted(string value)
        {
            if (value == null)
            {
                return "null";
            }

            var text = new StringBuilder(value.Length + 2).Append('"');
            foreach (char c in value)
            {
                if (c == '"' || c == '\\')
                {
                    text.Append('\\').Append(c);
                }
                else if (c < ' ')
                {
                    text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                }
                else
                {
                    text.Append(c);
                }
            }

            return text.Append('"').ToString();
        }
    }
}
