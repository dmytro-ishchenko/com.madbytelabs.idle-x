using System;
using System.Globalization;
using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys.Common;

namespace UI
{
    internal static class UiFormat
    {
        private static readonly string[] Scales =
        {
            K.Number.Thousand, K.Number.Million, K.Number.Billion,
            K.Number.Trillion, K.Number.Quadrillion, K.Number.Quintillion
        };

        // The game language can differ from the device and from the save file's invariant culture.
        private static readonly NumberFormatInfo Ukrainian = NumberFormatInfo.ReadOnly(new NumberFormatInfo
        {
            NumberDecimalSeparator = ",",
            NumberGroupSeparator = "\u00a0"
        });

        private static NumberFormatInfo Numbers => Loc.CurrentLanguage == "uk"
            ? Ukrainian : NumberFormatInfo.InvariantInfo;

        internal static string Unavailable => Loc.Get(K.Number.Unavailable);

        internal static string Progress(string current, string target) =>
            Loc.Get(K.Number.Progress, current, target);

        internal static string Change(string current, string next) =>
            Loc.Get(K.Number.Change, current, next);

        internal static string Group(string value, bool expanded) =>
            Loc.Get(expanded ? K.List.Expanded : K.List.Collapsed, value);

        internal static string Compact(float value)
        {
            if (!float.IsFinite(value)) return Unavailable;
            if (value < 0) return Loss(-value);

            double amount = Math.Round(value);
            if (amount < 1000) return amount.ToString("0", Numbers);

            int scale = -1;
            while (amount >= 1000)
            {
                amount /= 1000;
                scale++;
            }

            amount = Math.Round(amount, amount < 10 ? 1 : 0);
            if (amount >= 1000)
            {
                amount /= 1000;
                scale++;
            }

            // Never discard the order of magnitude when the table runs out of suffixes.
            if (scale >= Scales.Length) return value.ToString("0.#E+0", Numbers);
            return Loc.Get(Scales[scale], amount.ToString("0.#", Numbers));
        }

        internal static string Cost(float amount)
        {
            if (!float.IsFinite(amount)) return Unavailable;
            const float minimum = 0.01f;
            return amount is > 0 and < minimum
                ? Loc.Get(K.Number.Below, minimum.ToString("0.00", Numbers))
                : amount.ToString("0.##", Numbers);
        }

        internal static string Whole(double value) => double.IsFinite(value)
            ? Math.Floor(value).ToString("N0", Numbers) : Unavailable;

        internal static string Stock(float value) => float.IsFinite(value)
            ? value.ToString("#,0.##", Numbers) : Unavailable;

        internal static string Percent(float value) => float.IsFinite(value)
            ? Loc.Get(K.Number.Percent, value.ToString("0.##", Numbers)) : Unavailable;

        internal static string Gain(float amount) => float.IsFinite(amount)
            ? Loc.Get(K.Number.Gain, Compact(amount)) : Unavailable;

        internal static string Loss(float amount) => float.IsFinite(amount)
            ? Loc.Get(K.Number.Loss, Compact(amount)) : Unavailable;

        internal static string Clock(long seconds, bool alwaysShowHours = false) =>
            alwaysShowHours || seconds >= 3600
                ? Loc.Get(K.Clock.LongTime, seconds / 3600, seconds / 60 % 60, seconds % 60)
                : Loc.Get(K.Clock.ShortTime, seconds / 60, seconds % 60);
    }
}
