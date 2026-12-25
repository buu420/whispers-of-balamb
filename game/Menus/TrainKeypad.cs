using System;
using System.Buffers.Binary;
using Ff8.Launcher.Accessibility;

namespace Ff8.Accessibility.Menus;

// The four AMES windows can overlap. Focus alone cannot tell which prompts
// have appeared. Only remember digits from a complete, visible Rinoa page.
internal readonly record struct TrainWindows(string Digits, bool Enter, bool Result,
    string Climb, string Blue, string Red, string Feedback = null);

internal sealed class TrainKeypad
{
    private readonly LauncherSpeech speech;
    private ushort room;
    private string pending;
    private long lastCode;
    private long quietUntil;
    private bool repeated;
    private string climb;
    private string feedback;

    internal TrainKeypad(LauncherSpeech speech) => this.speech = speech;

    internal bool ReadingCode => pending != null;
    internal bool DeferCountdown(long now) => now < quietUntil;

    internal static string Decode(ReadOnlySpan<byte> page, ReadOnlySpan<byte> numbers)
    {
        if (numbers.Length < 16) return null;
        Span<char> digits = stackalloc char[4];
        int count = 0;
        for (int i = 0; i < page.Length; ++i)
        {
            int op = page[i];
            if (op is 0 or 1 or 7)
                return count == 4 ? $"{digits[0]}, {digits[1]}, {digits[2]}, {digits[3]}." : null;
            if (op >= 0x20 || op == 2) continue;
            if (++i == page.Length) break;
            if (op != 4) continue;
            if (count >= 4 || (page[i] != 0x30 + count && page[i] != 0x20 + count)) return null;
            uint digit = BinaryPrimitives.ReadUInt32LittleEndian(numbers.Slice(count * 4));
            if (digit is < 1 or > 4) return null;
            digits[count++] = (char)('0' + digit);
        }
        return null;
    }

    internal void Reset()
    {
        room = 0;
        pending = climb = feedback = null;
        quietUntil = lastCode = 0;
        repeated = false;
    }

    internal void Update(ushort field, TrainWindows visible, long now)
    {
        if (field != room)
        {
            Reset();
            room = field;
        }

        if (visible.Result || (visible.Climb != null && visible.Digits == null && !visible.Enter) ||
            (now - lastCode > 5000 && !(visible.Enter && repeated)))
            pending = null;
        if (visible.Digits != null && !visible.Result)
        {
            if (pending != visible.Digits)
            {
                speech.ResetDeduplication();
                if (speech.Speak(visible.Digits))
                {
                    pending = visible.Digits;
                    repeated = false;
                }
            }
            lastCode = now;
        }
        if (visible.Enter && !repeated && pending != null)
            repeated = speech.Speak("Enter. " + pending, interrupt: false);

        // The entry panel can close a few frames before the result
        // appears. Do not queue a countdown between those two windows.
        if (ReadingCode || visible.Enter || visible.Result) quietUntil = now + 1000;

        // Read the result even when a lookout owns the focused window.
        // Never put a patrol description or a party warning in this queue.
        if (visible.Feedback != null && visible.Feedback != feedback)
        {
            speech.ResetDeduplication();
            speech.Speak(visible.Feedback, interrupt: false);
        }
        feedback = visible.Feedback;
        if (visible.Climb != null && visible.Climb != climb && !ReadingCode && !visible.Result && !visible.Enter)
        {
            speech.ResetDeduplication();
            speech.Speak(visible.Climb, interrupt: false);
        }
        climb = ReadingCode || visible.Result || visible.Enter ? null : visible.Climb;
    }
}
