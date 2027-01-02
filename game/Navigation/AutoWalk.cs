using System;
using System.Collections.Generic;

namespace Ff8.Accessibility.Navigation;

// One selection in one controllable scene. This follows the same currently
// walkable route as the beacon, with a walk modifier for the Dollet slope.
internal sealed class AutoWalk
{
    private static readonly int[] Compass = { 1, 9, 8, 10, 2, 6, 4, 5 };
    private const int SlowStep = 16;
    private bool reversing;
    private int crossingDirection, lastDirection;
    private long crossingUntil, progressAt;
    private double bestDistance = double.PositiveInfinity;
    private FieldPoint crossingStart;
    private double crossingLimit;
    private FieldPoint? lastStep;
    private long stillSince;
    private long? obstruction;
    private FieldPoint? sample, progressPlayer, progressActor;
    private long sampleAt, movedAt;
    internal bool Pursuing { get; private set; }
    private readonly bool chasing;
    internal AutoWalk(bool chaseRunner = false) => chasing = chaseRunner;
    // Bit 5 tells the native takeover filter to leave manual Card taps alone.
    internal int WithContext(int direction) => chasing ? direction | 32 : direction;

    // This is a manual card challenge. Keep updating the same runner until
    // FFVIII takes control for the prompt. Never press or queue Card here.
    internal static bool ChaseRunner(FieldSnapshot frame, FieldTarget target) =>
        target.Kind == CueKind.Person && ActorFollow.CardRunner(frame.Id, target.Script, target.ActorModel);

    // At the right side of Laguna's bed the native press line faces
    // screen-up. Finish with a short turn, leaving Confirm to the player.
    private long? bedTurnUntil;
    internal bool TurningToBed(FieldSnapshot frame, FieldTarget target, long now)
    {
        if (!LagunaStory.Bed(frame, target)) return false;
        bedTurnUntil ??= now + 96;
        return now < bedTurnUntil.Value;
    }

    private long? lastInRange;
    internal bool AnnounceCardWindow(bool inRange, long now)
    {
        if (!inRange) return false;
        bool cue = lastInRange == null || now - lastInRange.Value >= 1500;
        lastInRange = now;
        return cue;
    }

    internal bool MatchPace(FieldSnapshot frame, FieldTarget target)
    {
        if (!target.CanConfirm || !ChaseRunner(frame, target) ||
            frame.Player.Position.PlanarDistance(target.Location.Position) > target.InteractionDistance * .75)
            return false;
        // At close range a full running stride can overtake the child.
        // Coast briefly, then steer again as soon as the gap opens.
        bestDistance = double.PositiveInfinity;
        obstruction = null;
        return true;
    }

    internal void ResumePursuit()
    {
        sample = progressPlayer = progressActor = null;
        Pursuing = false;
        bestDistance = double.PositiveInfinity;
        obstruction = null;
    }

    // Lead only on a clear stretch of floor. The beacon always uses the
    // actual actor, as do the native facing, reach and best-match checks.
    internal MeshLocation Intercept(FieldSnapshot frame, FieldTarget target, long now)
    {
        var live = target.Location;
        if (target.Kind != CueKind.Person || target.Waypoints != null || target.StopAtInteractionRange)
            return live;
        var point = live.Position;
        long elapsed = now - sampleAt;
        if (sample == null || elapsed > 350)
        {
            sample = point;
            sampleAt = now;
            Pursuing = false;
            return live;
        }
        var prior = sample.Value;
        double moved = prior.PlanarDistance(point);
        if (elapsed >= 60)
        {
            sample = point;
            sampleAt = now;
        }
        if (moved > 4 && moved <= 480)
        {
            Pursuing = true;
            movedAt = now;
        }
        else if (now - movedAt > 350) Pursuing = false;
        double gap = frame.Player.Position.PlanarDistance(point);
        if (!Pursuing || elapsed < 20 || moved <= 4 || moved > 480 ||
            gap < target.InteractionDistance + 150 || frame.Mesh == null) return live;
        double lead = Math.Min(Math.Min(200, gap * 0.3), moved * 210 / elapsed);
        var ahead = FieldPoint.Between(prior, point, 1 + lead / moved);
        if (!frame.Mesh.TryLocate(ahead, frame.Locks, frame.Reachable, out var floor, 48) ||
            !frame.Mesh.Traversable(live, floor, frame.Locks) ||
            !frame.Mesh.Traversable(frame.Player, floor, frame.Locks)) return live;
        foreach (var gate in frame.Targets)
            if (gate.Kind == CueKind.Exit && (gate.Location.Position.PlanarDistance(ahead) < 160 ||
                gate.GateA is FieldPoint a && gate.GateB is FieldPoint b &&
                FieldPoint.ClosestOnLine(a, b, ahead).PlanarDistance(ahead) < 160)) return live;
        foreach (var body in frame.Obstacles)
            if (body.Id != target.Id && body.Blocks(frame.Player.Position, floor.Position)) return live;
        return floor;
    }
    internal bool ApproachingStreetPause { get; private set; }

    // A stationary pedestrian can move away. Keep the selection, but only
    // for a bounded pause and only while the original scene owns movement.
    internal bool CanWait(long now)
    {
        obstruction ??= now;
        return now - obstruction.Value < 3000;
    }

    internal static int Direction(double degrees) =>
        Compass[(int)Math.Round(degrees / 45, MidpointRounding.AwayFromZero) & 7];

    // A clear line to the waypoint can become blocked when rounded to the
    // nearest D-pad direction. Check the actual next couple of field steps.
    private static int FieldDirection(FieldSnapshot frame, int targetId, FieldPoint toward, double gap, int retry)
    {
        double azimuth = frame.Azimuth(toward);
        int sector = (int)Math.Round(azimuth / 45, MidpointRounding.AwayFromZero);
        int direct = Compass[sector & 7];
        int side = azimuth < 45 * sector ? -1 : 1;
        // At the dormitory handoff an actor can occupy the approach even
        // when the triangle under it is open. Only try a forward diagonal
        // onto verified floor. Never use the retry to cross a second gate.
        if (retry != 0 && gap >= 72 && frame.Mesh != null)
        {
            int step = sector + side * retry;
            if (Clear(step, true)) return Compass[step & 7];
        }
        if (frame.Mesh == null || gap < 36 || Clear(sector)) return direct;
        if (Clear(sector + side)) return Compass[(sector + side) & 7];
        if (Clear(sector - side)) return Compass[(sector - side) & 7];
        // The native resolver can still slide along narrow edges.
        return direct;

        bool Clear(int step, bool recovering = false)
        {
            var start = frame.Player.Position;
            double angle = frame.FieldYaw * Math.PI / 128 - step * Math.PI / 4;
            double length = Math.Min(80, gap);
            var next = new FieldPoint(start.X + Math.Sin(angle) * length,
                start.Y - Math.Cos(angle) * length, start.Z);
            if (!frame.Mesh.TryLocate(next, frame.Locks, frame.Reachable, out var floor, 96) ||
                !frame.Mesh.Traversable(frame.Player, floor, frame.Locks)) return false;
            if (recovering)
            {
                if (next.PlanarDistance(floor.Position) > 2 ||
                    floor.Position.PlanarDistance(toward) >= gap) return false;
                foreach (var gate in frame.Targets)
                    if (gate.Kind == CueKind.Exit && gate.Id != targetId &&
                        floor.Position.PlanarDistance(gate.Location.Position) < 96) return false;
            }
            foreach (var body in frame.Obstacles)
            {
                if (body.Id == targetId) continue;
                var closest = FieldPoint.ClosestOnLine(start, floor.Position, body.Position);
                // Include the party's footprint while steering. At the side
                // hangar, two 48-unit bodies can still collide at 76 units.
                // Always allow a step that moves away from a nearby actor.
                // Keep two units of tolerance at a tangent. A legal diagonal
                // step can briefly skim the edge between successive frames.
                if (Math.Abs(closest.Z - body.Position.Z) < 128 && closest.PlanarDistance(start) > 1 &&
                    closest.PlanarDistance(body.Position) < body.Radius + 46) return false;
            }
            return true;
        }
    }

    // The machine now blocks the way to town. Retreat along the straight
    // deck until the jump back, even when a route to the far exit is blocked.
    // A missing jump must never lead us all the way back to the mountain.
    internal int? BridgeRetreat(FieldSnapshot frame, FieldTarget target, BridgeTurn turn, long now)
    {
        bool reverse = frame.Id == 321 && frame.StoryProgress == 125 && !frame.ScriptedJump &&
            target.Kind == CueKind.Exit && DolletChase.TownExit(target.Destination) && turn == BridgeTurn.Left;
        if (reversing != reverse)
        {
            reversing = reverse;
            bestDistance = double.PositiveInfinity;
            crossingDirection = lastDirection = 0;
            obstruction = null;
        }
        if (!reverse) return null;
        double x = frame.Player.Position.X;
        if (x + 20 < bestDistance)
        {
            bestDistance = x;
            progressAt = now;
        }
        return x <= -1500 || now - progressAt >= 2000 ? 0 : 4;
    }

    internal int Step(FieldSnapshot frame, FieldTarget target, IReadOnlyList<FieldPoint> route,
        double distance, long now)
    {
        int direction = RouteStep(frame, target, route, distance, now);
        if (direction != 0 && frame.Id == 328 && frame.StoryProgress == 125 &&
            target.Kind == CueKind.Exit && target.Destination == 322)
            direction |= SlowStep;
        return direction;
    }

    // The tomb's MAPJUMP script can update B486 several frames after
    // the party has passed the diagonal doorway. A crossing is measured
    // against the actual segment, never just the distance to a waypoint.
    internal bool PassedPassage(FieldSnapshot frame, FieldTarget target) =>
        crossingDirection != 0 && CrossedLine(frame, target, crossingStart);

    internal static bool CrossedLine(FieldSnapshot frame, FieldTarget target, FieldPoint from)
    {
        if (frame.Id is < 783 or > 787 || frame.TombPassage < 0 || target.Kind != CueKind.Exit ||
            target.Id is < 500 or > 503 || target.GateA is not FieldPoint a || target.GateB is not FieldPoint b)
            return false;
        FieldPoint to = frame.Player.Position;
        return FieldPoint.Side(a, b, from) * FieldPoint.Side(a, b, to) < 0 &&
            FieldPoint.Side(from, to, a) * FieldPoint.Side(from, to, b) <= 0;
    }

    private int RouteStep(FieldSnapshot frame, FieldTarget target, IReadOnlyList<FieldPoint> route,
        double distance, long now)
    {
        var player = frame.Player.Position;
        // dotown_1, Away: the line runs from (-700,100) to (200,200).
        // Only the outbound walk can continue after this one scripted pause.
        ApproachingStreetPause = frame.Id == 340 && frame.StoryProgress == 70 &&
            target.Kind == CueKind.Exit && target.Destination == 342 &&
            player.X is >= -780 and <= 280 && player.Y is >= -50 and <= 280;
        if (obstruction.HasValue)
        {
            progressAt += now - obstruction.Value;
            obstruction = null;
        }
        if (crossingDirection != 0)
        {
            if (now >= crossingUntil || player.PlanarDistance(crossingStart) >= crossingLimit) return 0;
            return crossingDirection;
        }
        // On the upper landing the last waypoint can end a few units
        // short of the elevator. Cross the wide doorway perpendicular
        // to its line instead of following the last stair sideways.
        if (frame.Id == 167 && target.Kind == CueKind.Exit && target.Destination == 172 &&
            target.GateA is FieldPoint left && target.GateB is FieldPoint right &&
            player.X > Math.Min(left.X, right.X) + 64 && player.X < Math.Max(left.X, right.X) - 64 &&
            Math.Abs(player.Z - left.Z) < 24 && left.Y - player.Y is >= 0 and < 112)
        {
            crossingStart = player;
            crossingLimit = 208;
            crossingUntil = now + 950;
            return crossingDirection = Direction(frame.Azimuth(new FieldPoint(player.X, left.Y + 96, left.Z)));
        }
        // The gap can stay constant on a chase. Progress requires both
        // actors to move. A runner alone cannot keep a stuck walk alive.
        if (distance + 20 < bestDistance || target.Kind == CueKind.Person &&
            progressPlayer is FieldPoint origin && player.PlanarDistance(origin) > 40 &&
            progressActor is FieldPoint previous && target.Location.Position.PlanarDistance(previous) > 40)
        {
            progressPlayer = player;
            progressActor = target.Location.Position;
            bestDistance = distance;
            progressAt = now;
        }
        if (now - progressAt >= 2000 || route.Count == 0) return 0;

        int leg = 0;
        while (leg + 1 < route.Count && player.PlanarDistance(route[leg]) < 36) leg++;
        var toward = route[leg];
        double gap = player.PlanarDistance(toward);
        int retry = 0;
        if (frame.Id is 679 or 685 or 686 or 691 or 702 or 741 or 742 or 784 or 785 or 786 ||
            frame.Id == 720 && target.Destination == 752 ||
            frame.Id is 241 or 242 or 243 && frame.StoryProgress == 145)
        {
            if (!lastStep.HasValue || player.PlanarDistance(lastStep.Value) > 12)
            {
                lastStep = player;
                stillSince = now;
            }
            // Retain the original stall deadline even if both attempts fail.
            retry = (now - stillSince) switch { >= 450 and < 800 => 1, >= 950 and < 1300 => -1, _ => 0 };
        }
        int direction = gap > 1 ? FieldDirection(frame, target.Id, toward, gap, retry) : lastDirection;
        if ((target.Kind == CueKind.Exit || target.CrossOnContact) && leg == route.Count - 1 && gap < 56)
        {
            // The last visible floor point can be several steps before the
            // actual line. Continue across the selected segment, never chase
            // the approach point backwards or start a route in the next area.
            double extra = 0;
            if (target.GateA is FieldPoint a && target.GateB is FieldPoint b)
            {
                double dx = b.X - a.X, dy = b.Y - a.Y;
                double length2 = dx * dx + dy * dy;
                if (length2 > 1)
                {
                    double t = ((player.X - a.X) * dx + (player.Y - a.Y) * dy) / length2;
                    var gate = FieldPoint.Between(a, b, Math.Clamp(t, 0.06, 0.94));
                    extra = player.PlanarDistance(gate);
                    if (extra > 1) direction = Direction(frame.Azimuth(gate));
                    else if (lastDirection != 0) direction = lastDirection;
                }
            }
            crossingStart = player;
            crossingLimit = Math.Min(1050, extra + 160);
            int timeout = frame.Id is >= 783 and <= 787 ? 1500 : 450;
            crossingUntil = now + Math.Min(1800, timeout + (long)(extra * 1.5));
            crossingDirection = direction;
        }
        return lastDirection = direction;
    }
}
