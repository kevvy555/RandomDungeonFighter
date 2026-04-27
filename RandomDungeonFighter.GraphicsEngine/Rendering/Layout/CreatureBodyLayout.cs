using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

/// <summary>
/// Computes the spatial layout for every renderable body part on a creature.
/// All offsets are normalised so that torso Width = 1.0.
/// Conversion to screen pixels happens at draw time.
///
/// Layout: top-down view (looking down at a person from above, facing forward).
///   Torso at Y=0 (centre of figure).
///   Head overlaps torso centre (negative Y = forward on screen).
///   Arms hang DOWNWARD alongside the torso from the shoulder line (+Y = toward feet).
///   Legs chain +Y from the torso centre (hip line through mid-depth) toward the feet, toes beyond the sole.
///
/// Dimension rules (front-facing view — Width is left-right, Height is top-to-bottom):
///   Most parts:
///     NormSize.X = part.Width  / torsoW  (horizontal span on screen)
///     NormSize.Y = part.Height / torsoW  (vertical span on screen)
///   Feet (standing top-down): <see cref="LimbLayoutEntry.NormSize"/> is Width × Depth (heel-to-toe
///     along screen +Y toward the toes). <see cref="LimbLayoutEntry.NormHeight"/> stores Height
///     (floor to ankle) for reference.
/// </summary>
public sealed class CreatureBodyLayout
{
    // ── Draw-order base priorities (lower = drawn first = further back) ──
    private const int DrawOrderOrgan        =  0;
    private const int DrawOrderWing         =  5;
    private const int DrawOrderFoot         =  8;
    private const int DrawOrderToe          =  9;
    private const int DrawOrderLowerLeg     = 10;
    private const int DrawOrderUpperLeg     = 11;
    private const int DrawOrderTail         = 12;
    private const int DrawOrderUpperArm     = 15;
    private const int DrawOrderLowerArm     = 16;
    private const int DrawOrderHand         = 17;
    private const int DrawOrderFinger       = 18;
    private const int DrawOrderShoulder     = 19;
    private const int DrawOrderTorso        = 21;
    private const int DrawOrderHead         = 40;
    private const int DrawOrderEar          = 41;
    private const int DrawOrderNose         = 42;
    private const int DrawOrderEye          = 43;

    private const float LegXSpread = 0.25f;

    public List<LimbLayoutEntry> ComputeLayout(IReadOnlyList<BodyPartComponent> parts)
    {
        if (parts == null || parts.Count == 0)
            return [];

        var torso = parts.FirstOrDefault(p => p.PartType == BodyPartType.Torso && !p.IsSevered);
        if (torso == null)
            return [];

        var result = new List<LimbLayoutEntry>();

        float torsoW = (float)torso.Width;
        if (torsoW <= 0f) torsoW = 0.01f;

        float torsoNormH = (float)torso.Depth / torsoW;

        var severedSet = BuildSeveredSet(parts);

        var byType = parts
            .Where(p => !p.IsSevered && !p.IsOrgan)
            .GroupBy(p => p.PartType)
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.SideIndex).ToList());

        // ── Torso at Y=0, centre of the figure ────────────────────────────
        float torsoCentreY = 0f;
        float torsoTopY    = torsoCentreY - torsoNormH * 0.5f;
        float torsoBottomY = torsoCentreY + torsoNormH * 0.5f;

        result.Add(new LimbLayoutEntry
        {
            Part = torso,
            RestOffset = new Vector2(0f, torsoCentreY),
            NormSize = new Vector2(1.0f, torsoNormH),
            DrawOrder = DrawOrderTorso,
            ParentPartType = BodyPartType.Torso,
            SideIndex = torso.SideIndex,
            IsOrgan = false,
        });

        // ── Head — above torso (negative Y) ───────────────────────────────
        float headCentreY = LayoutHeads(byType, torsoW, torsoCentreY, torsoNormH, result, severedSet);

        // ── Head sub-parts (ears, nose, antenna, mandible) ────────────────
        LayoutHeadSubParts(byType, parts, torsoW, headCentreY, result, severedSet);

        // ── Legs — chain +Y from torso centre (hip line through mid-depth) toward feet ──
        LayoutLegsDownward(byType, torsoW, torsoCentreY, result, severedSet);

        // ── Arms — hang DOWNWARD alongside the torso from shoulders ───────
        LayoutArmsDownward(byType, torsoW, torsoTopY, torsoNormH, result, severedSet);

        // ── Tail (behind/below torso) ─────────────────────────────────────
        LayoutTail(byType, torsoW, torsoCentreY, torsoNormH, result);

        // ── Wings (extend to either side of torso upper area) ─────────────
        if (byType.TryGetValue(BodyPartType.Wing, out var wings))
            LayoutWings(wings, torsoW, torsoCentreY, torsoNormH, result);

        // ── Organs — deferred until all containers are placed ─────────────
        LayoutOrgansDeferred(parts, torsoW, result);

        // ── Compute pivot offsets for articulated animation ───────────────
        ComputePivotOffsets(result);

        return result;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Legs — chain downward from torso centre (mid-depth hip line)
    // ═══════════════════════════════════════════════════════════════════════

    private void LayoutLegsDownward(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float hipLineY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        // Upper leg top edge aligns with the torso centre (same Y as torso RestOffset).
        float upperLegBottomY = LayoutUpperLegs(byType, torsoW, hipLineY, result, severedSet);

        // Lower leg top edge aligns with upper leg bottom edge, extends DOWN.
        float lowerLegBottomY = LayoutLowerLegs(byType, torsoW, upperLegBottomY, result, severedSet);

        // Foot heel on ankle line; sole extends +Y toward toes.
        LayoutFeet(byType, torsoW, lowerLegBottomY, result, severedSet);

        // Toes beyond the forward (+Y) sole edge.
        LayoutToes(byType, torsoW, result, severedSet);
    }

    private float LayoutUpperLegs(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float attachTopY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.UpperLeg, out var upperLegs) || upperLegs.Count == 0)
            return attachTopY;

        var left  = upperLegs.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = upperLegs.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        // Same convention as arms: Height / torso width is NormSize.Y (segment length along +Y).
        float normH = upperLegs[0].Height > 0 ? (float)upperLegs[0].Height / torsoW : 0.5f;
        float centreY = attachTopY + normH * 0.5f;

        PlaceLimbColumn(left,  torsoW, result, severedSet, BodyPartType.UpperLeg,
            -LegXSpread, centreY, DrawOrderUpperLeg, BodyPartType.Torso, normSizeH: -1f, normHeight: 0f);
        PlaceLimbColumn(right, torsoW, result, severedSet, BodyPartType.UpperLeg,
            +LegXSpread, centreY, DrawOrderUpperLeg, BodyPartType.Torso, normSizeH: -1f, normHeight: 0f);

        return attachTopY + normH;
    }

    private float LayoutLowerLegs(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float attachTopY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.LowerLeg, out var lowerLegs) || lowerLegs.Count == 0)
            return attachTopY;

        var left  = lowerLegs.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = lowerLegs.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        float normH = lowerLegs[0].Height > 0 ? (float)lowerLegs[0].Height / torsoW : 0.5f;
        float centreY = attachTopY + normH * 0.5f;

        PlaceLimbColumn(left,  torsoW, result, severedSet, BodyPartType.LowerLeg,
            -LegXSpread, centreY, DrawOrderLowerLeg, BodyPartType.UpperLeg, normSizeH: -1f, normHeight: 0f);
        PlaceLimbColumn(right, torsoW, result, severedSet, BodyPartType.LowerLeg,
            +LegXSpread, centreY, DrawOrderLowerLeg, BodyPartType.UpperLeg, normSizeH: -1f, normHeight: 0f);

        return attachTopY + normH;
    }

    private void LayoutFeet(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float ankleY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.Foot, out var feet) || feet.Count == 0)
            return;

        var left  = feet.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = feet.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        float footDepth = feet[0].Depth > 0 ? (float)feet[0].Depth / torsoW : 0.2f;
        float footCentreY = ankleY + footDepth * 0.5f;

        PlaceFootColumn(left,  torsoW, result, severedSet, BodyPartType.Foot,
            -LegXSpread, footCentreY, DrawOrderFoot, BodyPartType.LowerLeg);
        PlaceFootColumn(right, torsoW, result, severedSet, BodyPartType.Foot,
            +LegXSpread, footCentreY, DrawOrderFoot, BodyPartType.LowerLeg);
    }

    private void LayoutToes(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.Toe, out var toes) || toes.Count == 0)
            return;
        if (!byType.TryGetValue(BodyPartType.Foot, out var feet) || feet.Count == 0)
            return;

        // Pre-partition toes by side so each foot receives its own exclusive chunk.
        // Toes on one foot share the foot's SideIndex; suppress only when a leg/foot on that side is severed (not (Toe, Side) or one toe hides siblings).
        var leftToes = toes
            .Where(t => t.SideIndex % 2 == 0
                && !severedSet.Contains((BodyPartType.UpperLeg, t.SideIndex))
                && !severedSet.Contains((BodyPartType.LowerLeg, t.SideIndex))
                && !severedSet.Contains((BodyPartType.Foot, t.SideIndex)))
            .OrderBy(t => t.ComponentId.Value)
            .ToList();
        var rightToes = toes
            .Where(t => t.SideIndex % 2 != 0
                && !severedSet.Contains((BodyPartType.UpperLeg, t.SideIndex))
                && !severedSet.Contains((BodyPartType.LowerLeg, t.SideIndex))
                && !severedSet.Contains((BodyPartType.Foot, t.SideIndex)))
            .OrderBy(t => t.ComponentId.Value)
            .ToList();

        var leftFeet  = feet.Where(f => f.SideIndex % 2 == 0).OrderBy(f => f.SideIndex).ToList();
        var rightFeet = feet.Where(f => f.SideIndex % 2 != 0).OrderBy(f => f.SideIndex).ToList();

        LayoutToesForSide(leftFeet,  leftToes,  torsoW, result, severedSet);
        LayoutToesForSide(rightFeet, rightToes, torsoW, result, severedSet);
    }

    private static float FindFootLayoutCentreY(List<LimbLayoutEntry> layout, int footSideIndex)
    {
        foreach (var e in layout)
        {
            if (e.Part.PartType == BodyPartType.Foot && e.SideIndex == footSideIndex)
                return e.RestOffset.Y;
        }

        return 0f;
    }

    private void LayoutToesForSide(
        List<BodyPartComponent> sideFeet,
        List<BodyPartComponent> sideToes,
        float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (sideFeet.Count == 0 || sideToes.Count == 0) return;

        // Evenly partition toes across feet on this side.
        int toesPerFoot = sideToes.Count / sideFeet.Count;

        for (int fi = 0; fi < sideFeet.Count; fi++)
        {
            var foot = sideFeet[fi];
            if (severedSet.Contains((BodyPartType.Foot, foot.SideIndex))) continue;

            var myToes = sideToes.Skip(fi * toesPerFoot).Take(toesPerFoot).ToList();
            if (myToes.Count == 0) continue;

            float footNormW     = (float)foot.Width / torsoW;
            float footNormDepth = (float)foot.Depth / torsoW;
            float xSign = foot.SideIndex % 2 == 0 ? -1f : 1f;
            float footCentreX = xSign * LegXSpread;
            float footCentreY = FindFootLayoutCentreY(result, foot.SideIndex);

            float toeNormLen = (float)myToes[0].Height / torsoW;
            float toeNormThk = (float)myToes[0].Width  / torsoW * 0.8f;

            float footFrontY = footCentreY + footNormDepth * 0.5f;
            float toeCentreY = footFrontY + toeNormLen * 0.5f;

            float footLeftX  = footCentreX - footNormW * 0.5f;
            float totalToeW  = toeNormThk * myToes.Count;
            float gap        = (footNormW - totalToeW) / (myToes.Count + 1);

            for (int i = 0; i < myToes.Count; i++)
            {
                float tx = footLeftX + gap + i * (toeNormThk + gap) + toeNormThk * 0.5f;
                result.Add(new LimbLayoutEntry
                {
                    Part = myToes[i],
                    RestOffset = new Vector2(tx, toeCentreY),
                    NormSize = new Vector2(toeNormThk, toeNormLen),
                    NormHeight = (float)myToes[i].Height / torsoW,
                    DrawOrder = DrawOrderToe,
                    ParentPartType = BodyPartType.Foot,
                    SideIndex = myToes[i].SideIndex,
                    IsOrgan = false,
                });
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Arms — hang FORWARD from torso side edges (negative Y = forward)
    // ═══════════════════════════════════════════════════════════════════════
    private void LayoutArmsDownward(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float torsoTopY, float torsoNormH,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.UpperArm, out var upperArms) || upperArms.Count == 0)
            return;

        var shoulders = byType.GetValueOrDefault(BodyPartType.Shoulder, []);
        var lowerArms = byType.GetValueOrDefault(BodyPartType.LowerArm, []);
        var hands     = byType.GetValueOrDefault(BodyPartType.Hand,     []);
        var fingers   = byType.GetValueOrDefault(BodyPartType.Finger,   []);

        var left  = upperArms.Where(p => p.SideIndex % 2 == 0).OrderBy(p => p.SideIndex).ToList();
        var right = upperArms.Where(p => p.SideIndex % 2 != 0).OrderBy(p => p.SideIndex).ToList();

        LayoutArmSide(left,  shoulders, lowerArms, hands, fingers, torsoW, torsoTopY, torsoNormH, result, severedSet, isLeft: true);
        LayoutArmSide(right, shoulders, lowerArms, hands, fingers, torsoW, torsoTopY, torsoNormH, result, severedSet, isLeft: false);
    }

    private void LayoutArmSide(
        List<BodyPartComponent> upperArmParts,
        List<BodyPartComponent> shoulderParts,
        List<BodyPartComponent> lowerArmParts,
        List<BodyPartComponent> handParts,
        List<BodyPartComponent> fingerParts,
        float torsoW, float torsoTopY, float torsoNormH,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        bool isLeft)
    {
        float xSign = isLeft ? -1f : 1f;

        // Arms hang DOWNWARD (+Y) alongside the torso from the shoulder.
        // Dimension convention: Width = horizontal thickness, Height = vertical length.
        // Shoulder attachment: X = slightly outboard of legs, Y = upper torso (shoulder level).
        float armBaseX = xSign * 0.55f; // slightly outboard of torso edge
        float armBaseY = torsoTopY + torsoNormH * 0.2f; // shoulder ~20% down from torso top

        for (int idx = 0; idx < upperArmParts.Count; idx++)
        {
            var ua = upperArmParts[idx];
            int side = ua.SideIndex;
            if (severedSet.Contains((BodyPartType.UpperArm, side))) continue;

            // Width = horizontal thickness, Height = vertical length.
            float uaNormThk = (float)ua.Width  / torsoW;
            float uaNormLen = (float)ua.Height / torsoW;

            // Multiple arms stagger vertically along the shoulder line.
            float yStagger = upperArmParts.Count > 1
                ? (idx - (upperArmParts.Count - 1) / 2f) * uaNormThk * 1.2f
                : 0f;

            // Shoulder cap: resolved first so the arm attachment point can be offset correctly.
            // The arm starts from the shoulder CENTRE so the shoulder permanently straddles the
            // joint — no gap appears as the arm foreshortens/extends.
            float shoulderY = armBaseY + yStagger;
            var shoulderPart = shoulderParts.FirstOrDefault(p => p.SideIndex == side);
            float shNormD = shoulderPart != null ? (float)shoulderPart.Depth / torsoW : 0f;

            // Arm attachment = shoulder centre (half-depth below the shoulder top).
            float armAttachY = shoulderY + shNormD * 0.5f;
            float uaCentreY = armAttachY + uaNormLen * 0.5f;
            float uaBottomEdgeY = armAttachY + uaNormLen;

            result.Add(new LimbLayoutEntry
            {
                Part = ua,
                RestOffset = new Vector2(armBaseX, uaCentreY),
                NormSize = new Vector2(uaNormThk, uaNormLen),
                NormHeight = (float)ua.Height / torsoW,
                DrawOrder = DrawOrderUpperArm,
                ParentPartType = BodyPartType.Torso,
                SideIndex = side,
                IsOrgan = false,
            });

            // Shoulder cap: centred at armAttachY so it overlaps the arm top.
            // Drawn on top of the arm; foreshortens away as the arm extends.
            if (shoulderPart != null && !severedSet.Contains((BodyPartType.Shoulder, side)))
            {
                float shNormW = (float)shoulderPart.Width / torsoW;
                result.Add(new LimbLayoutEntry
                {
                    Part = shoulderPart,
                    RestOffset = new Vector2(armBaseX, armAttachY),
                    NormSize = new Vector2(shNormW, shNormD),
                    NormHeight = (float)shoulderPart.Height / torsoW,
                    DrawOrder = DrawOrderShoulder,
                    ParentPartType = BodyPartType.Torso,
                    SideIndex = side,
                    IsOrgan = false,
                });
            }

            float currentBottomY = uaBottomEdgeY;

            // Lower arm continues further DOWNWARD (+Y).
            // Pin child limbs to the inboard edge of the upper arm so extra width extends outboard.
            // Right arm (xSign=+1): inboard = left edge.  Left arm (xSign=-1): inboard = right edge.
            float uaInboardEdge = armBaseX - xSign * uaNormThk * 0.5f;

            var la = lowerArmParts.FirstOrDefault(p => p.SideIndex == side);
            if (la != null && !severedSet.Contains((BodyPartType.LowerArm, side)))
            {
                float laNormThk = (float)la.Width  / torsoW;
                float laNormLen = (float)la.Height / torsoW;
                float laCentreY = currentBottomY + laNormLen * 0.5f;
                float laCentreX = uaInboardEdge + xSign * laNormThk * 0.5f;

                result.Add(new LimbLayoutEntry
                {
                    Part = la,
                    RestOffset = new Vector2(laCentreX, laCentreY),
                    NormSize = new Vector2(laNormThk, laNormLen),
                    NormHeight = (float)la.Height / torsoW,
                    DrawOrder = DrawOrderLowerArm,
                    ParentPartType = BodyPartType.UpperArm,
                    SideIndex = side,
                    IsOrgan = false,
                });

                currentBottomY = currentBottomY + laNormLen;

                // Hand continues further DOWNWARD (+Y).
                var hand = handParts.FirstOrDefault(p => p.SideIndex == side);
                if (hand != null && !severedSet.Contains((BodyPartType.Hand, side)))
                {
                    float handNormW   = (float)hand.Width  / torsoW;
                    float handNormLen = (float)hand.Height / torsoW;
                    float handCentreY = currentBottomY + handNormLen * 0.5f;
                    float handCentreX = uaInboardEdge + xSign * handNormW * 0.5f;

                    result.Add(new LimbLayoutEntry
                    {
                        Part = hand,
                        RestOffset = new Vector2(handCentreX, handCentreY),
                        NormSize = new Vector2(handNormW, handNormLen),
                        NormHeight = (float)hand.Height / torsoW,
                        DrawOrder = DrawOrderHand,
                        ParentPartType = BodyPartType.LowerArm,
                        SideIndex = side,
                        IsOrgan = false,
                    });

                    float handBottomY = currentBottomY + handNormLen;

                    // Fingers spread HORIZONTALLY across the hand width at the bottom edge.
                    // With multiple arms per side, evenly partition same-side fingers by arm index.
                    bool isLeftHand = side % 2 == 0;
                    // Fingers on one hand share the hand's SideIndex; suppress when the arm/hand chain is severed (not (Finger, Side) or one finger hides siblings).
                    var allSidedFingers = fingerParts
                        .Where(f => (f.SideIndex % 2 == 0) == isLeftHand
                            && !severedSet.Contains((BodyPartType.UpperArm, f.SideIndex))
                            && !severedSet.Contains((BodyPartType.LowerArm, f.SideIndex))
                            && !severedSet.Contains((BodyPartType.Hand, f.SideIndex)))
                        .OrderBy(f => f.ComponentId.Value)
                        .ToList();

                    int armCount = upperArmParts.Count;
                    int fingersPerHand = armCount > 0 ? allSidedFingers.Count / armCount : allSidedFingers.Count;
                    var myFingers = allSidedFingers.Skip(idx * fingersPerHand).Take(fingersPerHand).ToList();

                    if (myFingers.Count > 0)
                    {
                        float rawFingerNormThk = (float)myFingers[0].Width  / torsoW;
                        float fingerNormLen    = (float)myFingers[0].Height / torsoW;

                        // Clamp finger thickness so the whole row fits inside the hand width.
                        // Leave a small inset so fingers never butt against the hand edges.
                        const float EdgeInset = 0.02f; // ~2% of hand width at each edge
                        float maxRowWidth = handNormW * (1f - 2f * EdgeInset);
                        float maxFingerNormThk = maxRowWidth / myFingers.Count;
                        float fingerNormThk = Math.Min(rawFingerNormThk, maxFingerNormThk);

                        // Fingers extend DOWNWARD from the hand's bottom edge.
                        float fingerCentreY = handBottomY + fingerNormLen * 0.5f;

                        // Distribute fingers HORIZONTALLY aligned to the inboard edge of the upper arm,
                        // extending outboard. Use (count + 1) equal gaps symmetrically.
                        float totalFingerWidth = fingerNormThk * myFingers.Count;
                        float availableSpace = Math.Max(0f, maxRowWidth - totalFingerWidth);
                        float gapSize = availableSpace / (myFingers.Count + 1);
                        // Inboard edge of the finger row aligns with the upper arm's inboard edge.
                        float fingerRowInboardEdge = uaInboardEdge;

                        for (int f = 0; f < myFingers.Count; f++)
                        {
                            float fx = fingerRowInboardEdge
                                     + xSign * (gapSize * (f + 1) + fingerNormThk * (f + 0.5f));

                            result.Add(new LimbLayoutEntry
                            {
                                Part = myFingers[f],
                                RestOffset = new Vector2(fx, fingerCentreY),
                                NormSize = new Vector2(fingerNormThk, fingerNormLen),
                                NormHeight = (float)myFingers[f].Height / torsoW,
                                DrawOrder = DrawOrderFinger,
                                ParentPartType = BodyPartType.Hand,
                                // Use the finger's own SideIndex so every finger gets a unique
                                // key in the pose applier dict. Without this, all fingers on one
                                // hand share the same key and overwrite each other, leaving only
                                // one finger reprojected during arm elevation post-processing.
                                SideIndex = myFingers[f].SideIndex,
                                IsOrgan = false,
                            });
                        }
                    }
                }
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Tail
    // ═══════════════════════════════════════════════════════════════════════

    private static void LayoutTail(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float torsoCentreY, float torsoNormH,
        List<LimbLayoutEntry> result)
    {
        if (!byType.TryGetValue(BodyPartType.Tail, out var tails))
            return;

        foreach (var tail in tails)
        {
            float tailNormW = (float)tail.Width  / torsoW;
            float tailNormH = (float)tail.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = tail,
                RestOffset = new Vector2(0f, torsoCentreY + torsoNormH * 0.5f + tailNormH * 0.5f),
                NormSize = new Vector2(tailNormW, tailNormH),
                DrawOrder = DrawOrderTail,
                ParentPartType = BodyPartType.Torso,
                SideIndex = tail.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Wings
    // ═══════════════════════════════════════════════════════════════════════

    private static void LayoutWings(
        List<BodyPartComponent> wings,
        float torsoW, float torsoCentreY, float torsoNormH,
        List<LimbLayoutEntry> result)
    {
        var left  = wings.Where(p => p.SideIndex % 2 == 0).ToList();
        var right = wings.Where(p => p.SideIndex % 2 != 0).ToList();

        float wingY = torsoCentreY - torsoNormH * 0.2f;

        foreach (var wing in left)
        {
            float wNormW = (float)wing.Width  / torsoW;
            float wNormH = (float)wing.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = wing,
                RestOffset = new Vector2(-(0.5f + wNormW * 0.5f), wingY),
                NormSize = new Vector2(wNormW, wNormH),
                DrawOrder = DrawOrderWing,
                ParentPartType = BodyPartType.Torso,
                SideIndex = wing.SideIndex,
                IsOrgan = false,
            });
        }

        foreach (var wing in right)
        {
            float wNormW = (float)wing.Width  / torsoW;
            float wNormH = (float)wing.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = wing,
                RestOffset = new Vector2(+(0.5f + wNormW * 0.5f), wingY),
                NormSize = new Vector2(wNormW, wNormH),
                DrawOrder = DrawOrderWing,
                ParentPartType = BodyPartType.Torso,
                SideIndex = wing.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Head — above torso (negative Y)
    // ═══════════════════════════════════════════════════════════════════════

    private float LayoutHeads(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        float torsoW, float torsoCentreY, float torsoNormH,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (!byType.TryGetValue(BodyPartType.Head, out var heads) || heads.Count == 0)
            return torsoCentreY - torsoNormH;

        float torsoTopY = torsoCentreY - torsoNormH * 0.5f;
        float headCentreY = torsoTopY;

        int count = heads.Count;
        for (int i = 0; i < count; i++)
        {
            var head = heads[i];
            if (severedSet.Contains((BodyPartType.Head, head.SideIndex))) continue;

            // Top-down view: head is a circle — use Width for both dimensions (equal radius).
            float headNormW = (float)head.Width / torsoW;
            float headNormH = headNormW;

            float xOffset = 0f;
            if (count > 1)
            {
                float spread = 0.7f;
                xOffset = -spread / 2f + spread * i / (count - 1);
            }

            // Top-down view: head circle overlaps the torso, centred on it.
            headCentreY = torsoCentreY;

            result.Add(new LimbLayoutEntry
            {
                Part = head,
                RestOffset = new Vector2(xOffset, headCentreY),
                NormSize = new Vector2(headNormW, headNormH),
                DrawOrder = DrawOrderHead,
                ParentPartType = BodyPartType.Torso,
                SideIndex = head.SideIndex,
                IsOrgan = false,
            });
        }

        return headCentreY;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Head sub-parts (ears, nose, antenna, mandible)
    // ═══════════════════════════════════════════════════════════════════════

    private void LayoutHeadSubParts(
        Dictionary<BodyPartType, List<BodyPartComponent>> byType,
        IReadOnlyList<BodyPartComponent> allParts,
        float torsoW, float headCentreY,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet)
    {
        if (byType.TryGetValue(BodyPartType.Ear, out var ears))
        {
            var leftEars  = ears.Where(p => p.SideIndex % 2 == 0).ToList();
            var rightEars = ears.Where(p => p.SideIndex % 2 != 0).ToList();

            float headNormHalfW = 0.5f;
            if (byType.TryGetValue(BodyPartType.Head, out var heads) && heads.Count > 0)
                headNormHalfW = (float)heads[0].Width / torsoW * 0.5f;

            foreach (var ear in leftEars)
            {
                if (severedSet.Contains((BodyPartType.Ear, ear.SideIndex))) continue;
                float earNormW = (float)ear.Width / torsoW;
                float earNormH = (float)ear.Height / torsoW;
                result.Add(new LimbLayoutEntry
                {
                    Part = ear,
                    RestOffset = new Vector2(-(headNormHalfW + earNormW * 0.5f), headCentreY),
                    NormSize = new Vector2(earNormW, earNormH),
                    DrawOrder = DrawOrderEar,
                    ParentPartType = BodyPartType.Head,
                    SideIndex = ear.SideIndex,
                    IsOrgan = false,
                });
            }

            foreach (var ear in rightEars)
            {
                if (severedSet.Contains((BodyPartType.Ear, ear.SideIndex))) continue;
                float earNormW = (float)ear.Width / torsoW;
                float earNormH = (float)ear.Height / torsoW;
                result.Add(new LimbLayoutEntry
                {
                    Part = ear,
                    RestOffset = new Vector2(+(headNormHalfW + earNormW * 0.5f), headCentreY),
                    NormSize = new Vector2(earNormW, earNormH),
                    DrawOrder = DrawOrderEar,
                    ParentPartType = BodyPartType.Head,
                    SideIndex = ear.SideIndex,
                    IsOrgan = false,
                });
            }
        }

        if (byType.TryGetValue(BodyPartType.Nose, out var noses))
        {
            foreach (var nose in noses)
            {
                if (severedSet.Contains((BodyPartType.Nose, nose.SideIndex))) continue;
                float noseNormW = (float)nose.Width / torsoW;
                float noseNormH = (float)nose.Height / torsoW;

                float headNormHalfD = 0.125f; // Default head depth/2
                if (byType.TryGetValue(BodyPartType.Head, out var heads) && heads.Count > 0)
                    headNormHalfD = (float)heads[0].Depth / torsoW * 0.5f;

                // Position nose in front of head (toward viewer in front-facing view)
                // Nose extends forward from the head's front edge
                float noseCentreY = headCentreY - headNormHalfD - noseNormH * 0.5f;

                result.Add(new LimbLayoutEntry
                {
                    Part = nose,
                    RestOffset = new Vector2(0f, noseCentreY),
                    NormSize = new Vector2(noseNormW, noseNormH),
                    DrawOrder = DrawOrderNose,
                    ParentPartType = BodyPartType.Head,
                    SideIndex = nose.SideIndex,
                    IsOrgan = false,
                });
            }
        }

        if (byType.TryGetValue(BodyPartType.Antenna, out var antennae))
        {
            var left  = antennae.Where(p => p.SideIndex % 2 == 0).ToList();
            var right = antennae.Where(p => p.SideIndex % 2 != 0).ToList();
            float headNormHalfW = byType.TryGetValue(BodyPartType.Head, out var hh) && hh.Count > 0
                ? (float)hh[0].Width / torsoW * 0.5f : 0.5f;
            float headTopY = headCentreY - (byType.TryGetValue(BodyPartType.Head, out var hh2) && hh2.Count > 0
                ? (float)hh2[0].Height / torsoW * 0.5f : 0.25f);

            PlaceAntennaOrMandible(left,  torsoW, result, severedSet, BodyPartType.Antenna,
                -headNormHalfW * 0.5f, headTopY, DrawOrderNose, xSign: -1f);
            PlaceAntennaOrMandible(right, torsoW, result, severedSet, BodyPartType.Antenna,
                +headNormHalfW * 0.5f, headTopY, DrawOrderNose, xSign: +1f);
        }

        if (byType.TryGetValue(BodyPartType.Mandible, out var mandibles))
        {
            var left  = mandibles.Where(p => p.SideIndex % 2 == 0).ToList();
            var right = mandibles.Where(p => p.SideIndex % 2 != 0).ToList();
            float headNormHalfW = byType.TryGetValue(BodyPartType.Head, out var hh) && hh.Count > 0
                ? (float)hh[0].Width / torsoW * 0.5f : 0.5f;

            PlaceAntennaOrMandible(left,  torsoW, result, severedSet, BodyPartType.Mandible,
                -headNormHalfW * 0.4f, headCentreY, DrawOrderNose, xSign: -1f);
            PlaceAntennaOrMandible(right, torsoW, result, severedSet, BodyPartType.Mandible,
                +headNormHalfW * 0.4f, headCentreY, DrawOrderNose, xSign: +1f);
        }
    }

    private static void PlaceAntennaOrMandible(
        List<BodyPartComponent> parts, float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        BodyPartType type,
        float baseX, float baseY,
        int drawOrder, float xSign)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            if (severedSet.Contains((type, p.SideIndex))) continue;
            float nW = (float)p.Width  / torsoW;
            float nH = (float)p.Height / torsoW;
            result.Add(new LimbLayoutEntry
            {
                Part = p,
                RestOffset = new Vector2(baseX + xSign * i * nW * 1.1f, baseY - nH * 0.5f),
                NormSize = new Vector2(nW, nH),
                DrawOrder = drawOrder,
                ParentPartType = BodyPartType.Head,
                SideIndex = p.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Organs (deferred placement)
    // ═══════════════════════════════════════════════════════════════════════

    private static void LayoutOrgansDeferred(
        IReadOnlyList<BodyPartComponent> allParts,
        float torsoW,
        List<LimbLayoutEntry> result)
    {
        // Same body part can appear more than once in result (e.g. mirrored placement passes);
        // ToDictionary would throw — last entry wins for organ parent lookup.
        var layoutByPartId = new Dictionary<Guid, LimbLayoutEntry>();
        foreach (var e in result)
            layoutByPartId[e.Part.ComponentId.Value] = e;

        foreach (var part in allParts)
        {
            if (!part.IsOrgan || part.IsSevered || !part.ParentBodyPartId.HasValue)
                continue;

            if (!layoutByPartId.TryGetValue(part.ParentBodyPartId.Value, out var containerEntry))
                continue;

            float cNormW = containerEntry.NormSize.X;
            float cNormD = containerEntry.NormSize.Y;

            var (organOffset, organSize) = GetOrganLayout(part.PartType, cNormW, cNormD);

            result.Add(new LimbLayoutEntry
            {
                Part = part,
                RestOffset = containerEntry.RestOffset + organOffset,
                NormSize = organSize,
                DrawOrder = containerEntry.DrawOrder - 1,
                ParentPartType = containerEntry.Part.PartType,
                SideIndex = part.SideIndex,
                IsOrgan = true,
            });
        }
    }

    private static (Vector2 offset, Vector2 size) GetOrganLayout(BodyPartType type, float cW, float cD)
    {
        return type switch
        {
            BodyPartType.Brain =>
                (Vector2.Zero,
                 new Vector2(cW * 0.55f, cD * 0.55f)),

            BodyPartType.Eye =>
                (new Vector2(0f, -cD * 0.3f),
                 new Vector2(cW * 0.25f, cD * 0.15f)),

            BodyPartType.Heart =>
                (new Vector2(0f, -cD * 0.2f),
                 new Vector2(cW * 0.22f, cD * 0.22f)),

            BodyPartType.Lung =>
                (new Vector2(-cW * 0.2f, -cD * 0.15f),
                 new Vector2(cW * 0.22f, cD * 0.28f)),

            BodyPartType.Liver =>
                (new Vector2(+cW * 0.2f, cD * 0.05f),
                 new Vector2(cW * 0.22f, cD * 0.18f)),

            BodyPartType.Kidney =>
                (new Vector2(+cW * 0.2f, cD * 0.25f),
                 new Vector2(cW * 0.14f, cD * 0.18f)),

            BodyPartType.Stomach =>
                (new Vector2(0f, cD * 0.1f),
                 new Vector2(cW * 0.28f, cD * 0.22f)),

            _ =>
                (Vector2.Zero, new Vector2(cW * 0.2f, cD * 0.2f)),
        };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Shared utility
    // ═══════════════════════════════════════════════════════════════════════

    private static void PlaceLimbColumn(
        List<BodyPartComponent> parts,
        float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        BodyPartType partType,
        float centreX, float centreY,
        int drawOrder,
        BodyPartType parentType,
        float normSizeH = -1f,
        float normHeight = 0f)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (severedSet.Contains((partType, part.SideIndex))) continue;

            float normW = (float)part.Width / torsoW;
            // normSizeH overrides the rendered height (NormSize.Y) independently of position spacing.
            float renderH = normSizeH >= 0f ? normSizeH : (float)part.Height / torsoW;

            float x = centreX + (centreX < 0 ? -1f : 1f) * i * normW * 1.1f;

            result.Add(new LimbLayoutEntry
            {
                Part = part,
                RestOffset = new Vector2(x, centreY),
                NormSize = new Vector2(normW, renderH),
                NormHeight = normHeight > 0f ? normHeight : (float)part.Height / torsoW,
                DrawOrder = drawOrder,
                ParentPartType = parentType,
                SideIndex = part.SideIndex,
                IsOrgan = false,
            });
        }
    }

    private static void PlaceFootColumn(
        List<BodyPartComponent> parts,
        float torsoW,
        List<LimbLayoutEntry> result,
        HashSet<(BodyPartType, int)> severedSet,
        BodyPartType partType,
        float centreX, float centreY,
        int drawOrder,
        BodyPartType parentType)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (severedSet.Contains((partType, part.SideIndex))) continue;

            // Top-down footprint: Width × Depth (heel-to-toe). Height = ankle rise (stored only).
            float normW = (float)part.Width / torsoW;
            float normD = (float)part.Depth / torsoW;
            float normH = (float)part.Height / torsoW;

            float x = centreX + (centreX < 0 ? -1f : 1f) * i * normW * 1.1f;

            result.Add(new LimbLayoutEntry
            {
                Part = part,
                RestOffset = new Vector2(x, centreY),
                NormSize = new Vector2(normW, normD),
                NormHeight = normH,
                DrawOrder = drawOrder,
                ParentPartType = parentType,
                SideIndex = part.SideIndex,
                IsOrgan = false,
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Severed set
    // ═══════════════════════════════════════════════════════════════════════

    private static HashSet<(BodyPartType, int)> BuildSeveredSet(IReadOnlyList<BodyPartComponent> parts)
    {
        var severed = new HashSet<(BodyPartType, int)>();
        foreach (var part in parts)
        {
            if (!part.IsSevered || part.IsOrgan) continue;
            severed.Add((part.PartType, part.SideIndex));
            PropagateChildSeverance(part.PartType, part.SideIndex, severed);
        }
        return severed;
    }

    private static void PropagateChildSeverance(
        BodyPartType parentType, int sideIndex,
        HashSet<(BodyPartType, int)> severed)
    {
        foreach (var childType in LimbHierarchyRules.GetChildTypes(parentType))
        {
            if (severed.Add((childType, sideIndex)))
                PropagateChildSeverance(childType, sideIndex, severed);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Pivot offsets for articulated animation
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Assigns pivot offsets to each layout entry. The pivot offset is the
    /// normalised offset from the part centre to the joint where this part
    /// attaches to its parent.
    ///
    /// Convention (top-down forward-facing view):
    ///   Torso: pivot at centre (0, 0) — it is the root.
    ///   Limb chains (arms, legs): pivot at the parent-facing end = top
    ///     of the part in its local space → (0, -NormHeight/2).
    ///   Head: pivot at neck = bottom of head → (0, +NormHeight/2).
    ///   Tail: pivot at base (torso end) → (0, -NormHeight/2).
    ///   Organs: no pivot (organs inherit parent transform directly).
    /// </summary>
    private static void ComputePivotOffsets(List<LimbLayoutEntry> layout)
    {
        foreach (var entry in layout)
        {
            if (entry.IsOrgan)
            {
                entry.PivotOffset = Vector2.Zero;
                continue;
            }

            entry.PivotOffset = entry.Part.PartType switch
            {
                // Root: pivot at centre
                BodyPartType.Torso => Vector2.Zero,

                // Head: pivot at neck (bottom of head, towards torso)
                BodyPartType.Head => new Vector2(0f, entry.NormSize.Y * 0.5f),

                // Arm chain: pivot at parent-facing end (top of each part)
                BodyPartType.UpperArm => new Vector2(0f, -entry.NormSize.Y * 0.5f),
                BodyPartType.LowerArm => new Vector2(0f, -entry.NormSize.Y * 0.5f),
                BodyPartType.Hand     => new Vector2(0f, -entry.NormSize.Y * 0.5f),
                BodyPartType.Finger   => new Vector2(0f, -entry.NormSize.Y * 0.5f),

                // Leg chain: pivot at parent-facing end (top of each part)
                BodyPartType.UpperLeg => new Vector2(0f, -entry.NormSize.Y * 0.5f),
                BodyPartType.LowerLeg => new Vector2(0f, -entry.NormSize.Y * 0.5f),
                BodyPartType.Foot     => new Vector2(0f, -entry.NormSize.Y * 0.5f),
                BodyPartType.Toe      => new Vector2(0f, -entry.NormSize.Y * 0.5f),

                // Tail: pivot at base (torso end)
                BodyPartType.Tail => new Vector2(0f, -entry.NormSize.Y * 0.5f),

                // Wings: pivot at inner edge (torso side)
                BodyPartType.Wing => new Vector2(
                    entry.IsLeftSide ? entry.NormSize.X * 0.5f : -entry.NormSize.X * 0.5f,
                    0f),

                // Head sub-parts: pivot at centre
                _ => Vector2.Zero,
            };
        }
    }
}
