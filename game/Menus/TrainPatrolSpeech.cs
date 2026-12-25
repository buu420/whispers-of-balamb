using System;
using Ff8.Accessibility.Navigation;
using Ff8.Launcher.Accessibility;

namespace Ff8.Accessibility.Menus;

internal sealed class TrainPatrolSpeech
{
    private const uint HeldFieldControls = 0x01ce48b0;
    private const uint CurrentField = 0x01cd2fc0;
    private const uint Actors = 0x01d9cf88;
    private const uint ActorCount = 0x01d9d019;
    private const int ActorSize = 612;

    // Apertures in the two escort cars, in the native 320-wide camera view
    // at the end of the scripted pan. The narrow door glass is included.
    // Leave space at the edges so an actor behind a pillar stays silent.
    private static readonly (int Left, int Right)[] LeftWindows =
    {
        (11, 42), (52, 84), (94, 125), (135, 166), (176, 208), (283, 294)
    };
    private static readonly (int Left, int Right)[] RightWindows =
    {
        (24, 32), (107, 137), (149, 179), (190, 221), (231, 262), (273, 303)
    };

    private readonly GuestMemory memory;
    private readonly TextWindowReader windows;
    private readonly TrainKeypad keypad;
    private ushort room;
    private readonly TrainGuardCues signals;
    internal bool Monitoring { get; private set; }
    internal bool ReadingCode => keypad.ReadingCode;
    internal bool QueueSpeech { get; private set; }
    internal bool DeferCountdown(long now) => keypad.DeferCountdown(now);
    private readonly byte[] camera = new byte[40];
    private readonly byte[] guards = new byte[ActorSize + 0xba];
    private long nextSample;
    private bool looking;

    internal TrainPatrolSpeech(GuestMemory memory, TextWindowReader windows, LauncherSpeech speech, Action<TrainCue> cue)
    {
        this.memory = memory;
        this.windows = windows;
        signals = new TrainGuardCues(cue);
        keypad = new TrainKeypad(speech);
    }

    internal void Reset()
    {
        keypad.Reset();
        room = 0;
        Monitoring = QueueSpeech = looking = false;
        nextSample = 0;
        signals.Reset();
    }

    internal bool Update(uint loop, ushort field, long now, Func<bool> hasFocus, MenuFocus? focus, bool timerVisible)
    {
        QueueSpeech = false;
        if (field is not (896 or 902 or 903) || !hasFocus())
        {
            if (room != 0) Reset();
            return false;
        }
        if (room != field) Reset();
        room = field;
        TrainWindows visible = windows.ReadTrain(loop, field);
        if (!memory.Word(CurrentField, out ushort current) || current != field || !hasFocus())
        {
            Reset();
            return false;
        }
        keypad.Update(field, timerVisible ? visible : visible with { Climb = null }, now);
        QueueSpeech = ReadingCode || (field != 896 && (visible.Result || visible.Enter));
        Monitoring = timerVisible && field != 896;
        if (Monitoring)
        {
            signals.Lookouts(now, visible.Blue != null, visible.Red != null);
            Sample(field, now, hasFocus, visible.Climb != null && !QueueSpeech);
        }
        else
        {
            signals.Reset();
            looking = false;
            nextSample = 0;
        }
        return TextWindowReader.HandledTrainWindow(focus, visible, ReadingCode);
    }

    private void Sample(ushort field, long now, Func<bool> hasFocus, bool climbPrompt)
    {
        if (now < nextSample) return;
        nextSample = now + 20;

        bool left = field == 902;
        int control = left ? 4 : 8;
        short pan = left ? (short)28 : (short)-4;
        int firstActor = left ? 5 : 3;
        if (!FieldCamera.TryRead(memory, camera, out FieldCamera view, out short scroll) ||
            !memory.Byte(ActorCount, out byte count) || count <= firstActor + 1 || count > 64 ||
            !memory.Dword(Actors, out uint address) || address < 0x00400000 ||
            !memory.Read(address + (uint)(firstActor * ActorSize + 0x160), guards, guards.Length) ||
            !memory.Word(CurrentField, out ushort current) || current != field || !hasFocus())
        {
            signals.LoseView();
            return;
        }

        Sighting? blue = ReadGuard(0, firstActor, left ? 43 : 27, view, scroll, pan, left);
        Sighting? red = ReadGuard(ActorSize, firstActor + 1, left ? 49 : 33, view, scroll, pan, left);
        bool inspecting = IsLooking(control) && Math.Abs(scroll - pan) <= 8;
        if (looking != inspecting) signals.LoseView();
        looking = inspecting;
        bool overlap = blue is Sighting b && red is Sighting r && Math.Abs(b.ScreenX - r.ScreenX) < 10;
        if (overlap)
        {
            signals.LoseView();
            return;
        }

        // The second escort faces the other way. Only measure movement
        // between sightings through glass, never from a hidden position.
        double sign = left ? 1 : -1;
        // On detection the game also sweeps the guards back into
        // place. Never treat that reset as a turn on the roof.
        signals.Observe(now, sign * blue?.TrackY, sign * red?.TrackY, inspecting && climbPrompt);
    }

    private bool IsLooking(int control) => memory.Word(HeldFieldControls, out ushort held) && (held & control) != 0;

    private Sighting? ReadGuard(int offset, int model, int script, FieldCamera view, short scroll, short pan, bool left)
    {
        if ((guards[offset] & 8) != 0 || BitConverter.ToInt16(guards, offset + 0xb8) != model ||
            BitConverter.ToUInt16(guards, offset + 0x18) != script) return null;

        double x = BitConverter.ToInt32(guards, offset + 0x30) / 4096.0;
        double y = BitConverter.ToInt32(guards, offset + 0x34) / 4096.0;
        double z = BitConverter.ToInt32(guards, offset + 0x38) / 4096.0;
        if (Math.Abs(z - 264) > 16 || !view.TryProject(new FieldPoint(x, y, z + 225), out double sx, out double sy) ||
            sx is < 4 or > 316 || sy is < 126 or > 166) return null;

        double apertureX = sx + scroll - pan;
        foreach (var window in left ? LeftWindows : RightWindows)
            if (apertureX >= window.Left && apertureX <= window.Right) return new Sighting(y, sx);
        return null;
    }

    private readonly record struct Sighting(double TrackY, double ScreenX);
}

// A warning may come from a lookout, a visible approach, or both. Only
// the visible motion of each guard can establish that both are heading back.
internal sealed class TrainGuardCues
{
    private readonly Action<TrainCue> play;
    private readonly Track blue = new();
    private readonly Track red = new();
    private bool returned;

    internal TrainGuardCues(Action<TrainCue> play) => this.play = play;

    internal void Reset()
    {
        blue.Reset();
        red.Reset();
        returned = false;
    }

    internal void LoseView()
    {
        blue.LoseView();
        red.LoseView();
    }

    internal void Lookouts(long now, bool blueWarning, bool redWarning)
    {
        if (blue.Warning(now, blueWarning)) Approach(blue, TrainCue.Blue);
        if (red.Warning(now, redWarning)) Approach(red, TrainCue.Red);
    }

    internal void Observe(long now, double? bluePosition, double? redPosition, bool watchingFromRoof)
    {
        if (blue.Incoming(now, bluePosition)) Approach(blue, TrainCue.Blue);
        if (red.Incoming(now, redPosition)) Approach(red, TrainCue.Red);
        if (!watchingFromRoof)
        {
            blue.ForgetDeparture();
            red.ForgetDeparture();
            return;
        }
        if (returned || !blue.Departing(now) || !red.Departing(now)) return;
        returned = true;
        play?.Invoke(TrainCue.Return);
    }

    private void Approach(Track track, TrainCue tone)
    {
        returned = false;
        if (track.Warned) return;
        track.Warned = true;
        play?.Invoke(tone);
    }

    private sealed class Track
    {
        private double? position;
        private long sampled;
        private long? lastApproach;
        private long? departure;
        private bool warning;
        internal bool Warned;

        internal void Reset()
        {
            LoseView();
            lastApproach = null;
            warning = Warned = false;
        }

        internal void LoseView()
        {
            position = null;
            departure = null;
        }

        internal bool Warning(long now, bool visible)
        {
            bool rising = visible && !warning;
            warning = visible;
            return rising && Approach(now);
        }

        // The player may have looked away for the entire return trip.
        // A new warning after a long gap must still sound. A brief loss of
        // sight alone is never a reason to emit a cue.
        private bool Approach(long now)
        {
            if (lastApproach.HasValue && now - lastApproach.Value > 12000) Warned = false;
            lastApproach = now;
            departure = null;
            return true;
        }

        // Staggered turns can be separated by window pillars. A return
        // needs two recent, independently witnessed outward movements.
        internal void ForgetDeparture() => departure = null;
        internal bool Departing(long now) => departure.HasValue && now - departure.Value <= 2500;

        internal bool Incoming(long now, double? current)
        {
            if (current == null) return false;
            if (!position.HasValue || now - sampled > 300)
            {
                position = current;
                sampled = now;
                return false;
            }
            // Individual steps can be only 5 or 7 units at the faster
            // polling rate. Accumulate small steps over a short interval.
            double delta = current.Value - position.Value;
            if (Math.Abs(delta) < 8) return false;
            position = current;
            sampled = now;
            if (delta > 0) return Approach(now);
            departure = now;
            Warned = false;
            return false;
        }
    }
}
